// Guarded Suspension in JavaScript. Plain JavaScript has no blocking threads, so a tiny deterministic scheduler
// models the interleaving: explicit ticks, and a waiting caller that is parked and resumed by a notify.
// It shows the rules of the pattern, not real thread behaviour; real code would block in wait().

const PRODUCER_AT = 4; // the producer adds its job on this tick
let tick = 0;
const log = (text) => console.log(`tick ${tick}: ${text}`);

class GuardedQueue { // guarded object
  #items = [];
  #waiter = null; // the suspended caller, if any
  checks = 0;

  #guard() { // guard condition: there is a job to take
    this.checks += 1;
    return this.#items.length > 0;
  }

  take(caller, resumed = false) {
    const verb = resumed ? "resumes, checks" : "checks";
    if (!this.#guard()) { // the caller re-checks the guard every time it wakes, never assumes it
      log(`${caller} ${verb} guard: false, suspends`);
      this.#waiter = caller;
      return;
    }
    log(`${caller} ${verb} guard: true, takes ${this.#items.shift()}`);
  }

  put(job) { // changes the state first, then notifies
    this.#items.push(job);
    log(`producer adds ${job}, notifies`);
    const caller = this.#waiter;
    this.#waiter = null;
    if (caller) this.take(caller, true); // the woken caller runs the guard check again
  }
}

const queue = new GuardedQueue();
const wastedPolls = 0; // a suspended caller never loops, so there are no polls to waste

for (tick = 1; tick <= PRODUCER_AT; tick++) {
  if (tick === 1) queue.take("consumer");
  else if (tick < PRODUCER_AT) log("consumer is suspended (no checks)");
  else queue.put("job-1");
}
console.log(`guard checks: ${queue.checks}, wasted polls: ${wastedPolls}`);
