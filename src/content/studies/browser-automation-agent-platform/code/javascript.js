// A browser agent's step loop with its stop rules, a domain allow list checked on every hop, a credential vault that
// the model never reads from, and the cost of a task, in JavaScript.
// Every number is an illustration, not a measurement. Money is in millionths of a dollar so the arithmetic stays exact.
const MAX_STEPS = 10, WALL_SECONDS = 120, REPEAT_LIMIT = 3;

function actionAt(kind, i) {
  // A scripted agent: the action it picks at step i and the page it sees (a short page id).
  if (kind === "happy") return [["open", "type", "click", "scroll", "click", "done"][i], "p" + i];
  if (kind === "popup") return i === 0 ? ["open", "p0"] : ["click7", "popup"];
  if (kind === "scroll") return ["scroll", "s" + i];
  return ["click", "d" + i];
}

function runLoop(kind, secondsPerStep) {
  let elapsed = 0, last = null, repeats = 0;
  for (let i = 0; i < MAX_STEPS; i++) {
    const [action, page] = actionAt(kind, i);
    const steps = i + 1;
    elapsed += secondsPerStep;
    if (action === "done") return ["finished", steps];
    const key = action + "@" + page;
    repeats = key === last ? repeats + 1 : 1;
    last = key;
    if (repeats > REPEAT_LIMIT) return ["stopped, same action on the same page", steps];
    if (elapsed >= WALL_SECONDS) return ["stopped, wall-clock limit", steps];
  }
  return ["stopped, step budget", MAX_STEPS];
}

for (const [kind, secs] of [["happy", 6], ["popup", 6], ["scroll", 6], ["slow", 20]]) {
  const [reason, steps] = runLoop(kind, secs);
  console.log(`${kind}: ${reason} after ${steps} steps`);
}

// Domain allow list: the host or a subdomain of it, matched on a dot boundary, and checked on every redirect hop.
const ALLOW = ["example.org", "shop.example.com"];
const allowed = (host) => ALLOW.some((a) => host === a || host.endsWith("." + a));

for (const host of ["example.org", "www.example.org", "example.org.evil.net", "notexample.org", "shop.example.com", "203.0.113.9"]) {
  console.log(`${host}: ${allowed(host) ? "allowed" : "blocked"}`);
}
const chain = ["shop.example.com", "pay.example.org", "evil.example.net"];
for (let hop = 1; hop <= chain.length; hop++) {
  if (!allowed(chain[hop - 1])) {
    console.log(`redirect chain: blocked at hop ${hop} (${chain[hop - 1]})`);
    break;
  }
}

// Credential vault: the model writes a reference, the executor fills the real value only on a host the secret is bound to.
const VAULT = { shop_password: ["s3cret-pass", "shop.example.com"] };
const transcript = [];

function fill(ref, host) {
  const [value, bound] = VAULT[ref];
  const ok = host === bound;
  transcript.push(`type {{vault:${ref}}} on ${host} -> ${ok ? "filled" : "refused, host not bound"}`);
  return ok ? value : null;
}

const typed = [fill("shop_password", "shop.example.com"), fill("shop_password", "pay.example.org")];
for (const line of transcript) console.log(line);
const leaks = transcript.filter((line) => line.includes("s3cret-pass")).length;
console.log(`values typed into pages: ${typed.filter((t) => t).length}, secret values in the model transcript: ${leaks}`);

// Capacity and cost. Tokens per step are the same every step, which a real history is not.
const TASKS = 200000, PEAK_TIMES = 5, STEPS = 25, SECS = 6, PERSON_PERCENT = 5, WAIT = 120, HEADROOM = 25;
const ceilDiv = (a, b) => Math.floor((a + b - 1) / b);
const held = STEPS * SECS + Math.floor((PERSON_PERCENT * WAIT) / 100);
const busyNum = TASKS * PEAK_TIMES * held * (100 + HEADROOM);
const capacity = ceilDiv(busyNum, 86400 * 100);
const hosts = ceilDiv(capacity * 1536, 128 * 1024);
console.log(`session held ${held} s, capacity ${capacity} sessions, ${hosts} hosts`);
const IN_TOK = 6000, OUT_TOK = 300, PRICE_IN = 3, PRICE_OUT = 15; // tokens per step, millionths of a dollar per token
const stepCost = IN_TOK * PRICE_IN + OUT_TOK * PRICE_OUT;
const hostPerTask = Math.floor((hosts * 24 * 250 * 10000) / TASKS); // host price 250 cents an hour, converted to millionths

const money = (micro) => `$${Math.floor(micro / 1000000)}.${String(Math.floor((micro % 1000000) / 100)).padStart(4, "0")}`;

console.log(`model cost ${money(stepCost * STEPS)}, host cost ${money(hostPerTask)}, total ${money(stepCost * STEPS + hostPerTask)} per task`);
console.log(`a task that runs to the 30 step budget costs ${money(stepCost * 30 + hostPerTask)}`);
