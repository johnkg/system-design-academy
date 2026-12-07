// Thread-Specific Storage in JavaScript. Plain JavaScript has no threads, so the unit of isolation is the
// async call chain: AsyncLocalStorage (node:async_hooks) keeps one value per chain, even across awaits.
// These are async chains on one thread, not real threads. A turnstile (test scaffolding, not part of the pattern)
// forces a fixed interleaving, so the output is the same on every run.
import { AsyncLocalStorage } from "node:async_hooks";

const requestId = new AsyncLocalStorage(); // the accessor: one shared object, one slot per async chain

let wrong = 0;
function log(request, step) { // deep helper: no id parameter, reads the current chain's slot
  const seen = requestId.getStore();
  if (seen !== request) wrong += 1;
  console.log(`request ${request} ${step}: log shows id ${seen}${seen === request ? "" : " (WRONG)"}`);
}

class Turnstile { // lets each worker run its next step only when the schedule names it
  constructor(order) { this.order = order; this.pos = 0; this.waiting = []; }
  async turn(name, fn) {
    while (this.order[this.pos] !== name) await new Promise((resolve) => this.waiting.push(resolve));
    fn();
    this.pos += 1;
    const woken = this.waiting; this.waiting = [];
    woken.forEach((resolve) => resolve());
  }
}

const turnstile = new Turnstile(["A", "B", "A", "B", "A", "B"]);

function worker(request) {
  // run() fills this chain's slot and removes it when the chain ends, so nothing leaks.
  return requestId.run(request, async () => {
    await turnstile.turn(request, () => log(request, "start"));
    await turnstile.turn(request, () => log(request, "validate"));
    await turnstile.turn(request, () => log(request, "save"));
  });
}

await Promise.all([worker("A"), worker("B")]);
console.log(`wrong log lines: ${wrong}`);
console.log(`main thread sees id: ${requestId.getStore() ?? "none"}`);
