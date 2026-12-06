// A policy check on tool and arguments, an idempotency store, short-lived tokens, a rate and spend cap, a kill switch
// and the size of the approval queue, in JavaScript.
// All numbers are an example, not measurements.

// 1. Policy: the default is deny. A rule can look at the tool, an argument and where the data in the context came from.
const AUTO_REFUND_MAX = 50; // dollars a refund can be without a human

function decide(tool, amount, untrustedContext) {
  if (tool === "read_order") return "allow";
  if (tool === "refund") return amount <= AUTO_REFUND_MAX ? "allow" : "hold";
  if (tool === "send_email") return untrustedContext ? "hold" : "allow";
  return "deny"; // no rule for this tool
}

const calls = [["read_order", 0, true], ["refund", 30, false], ["refund", 120, false], ["send_email", 0, true], ["send_email", 0, false], ["delete_customer", 0, false]];
for (const [tool, amount, untrusted] of calls) {
  console.log(`${tool} amount ${amount} untrusted context ${untrusted}: ${decide(tool, amount, untrusted)}`);
}

// 2. Idempotency: the first result is stored under the key, and a retry gets it back without calling the tool.
const store = new Map();
let refundsMade = 0;

function refund(key, amount) {
  if (store.has(key)) return store.get(key) === amount ? "replayed" : "refused, key used with other arguments";
  refundsMade += 1;
  store.set(key, amount);
  return "executed";
}

for (const [key, amount] of [["run7-step3", 120], ["run7-step3", 120], ["run7-step3", 2000]]) {
  console.log(`refund ${key} ${amount}: ${refund(key, amount)}`);
}
console.log(`refunds made: ${refundsMade}`);

// 3. A scoped token that lives 300 seconds.
const TTL = 300;
const issuedAt = 0;
for (const now of [200, 301]) {
  console.log(`token used at ${now} s: ${now - issuedAt <= TTL ? "valid" : "expired"}`);
}

// 4. A hijacked agent tries a 200 dollar refund over and over, at 20 attempts a minute, until the kill switch is used.
function attack(rate, cap, amount, threshold, attempts, minutes) {
  const perMinute = Math.min(attempts, rate);
  const allowed = perMinute * minutes;
  const rateRejected = (attempts - perMinute) * minutes;
  if (amount > threshold) return [0, allowed, 0, rateRejected, 0];
  const executed = Math.min(allowed, Math.floor(cap / amount));
  return [executed, 0, allowed - executed, rateRejected, executed * amount];
}

function report(label, rate, cap, threshold, minutes) {
  const [executed, held, capRefused, rateRejected, money] = attack(rate, cap, 200, threshold, 20, minutes);
  console.log(`${label}: executed ${executed}, held ${held}, refused by cap ${capRefused}, refused by rate ${rateRejected}, money moved ${money} dollars`);
}

report("rate 60, cap 5000, threshold 500, kill after 10 min", 60, 5000, 500, 10);
report("rate 60, cap 20000, threshold 500, kill after 10 min", 60, 20000, 500, 10);
report("rate 60, cap 20000, threshold 500, kill after 1 min", 60, 20000, 500, 1);
report("rate 60, cap 5000, threshold 100, kill after 10 min", 60, 5000, 100, 10);
report("rate 5, cap 5000, threshold 100, kill after 10 min", 5, 5000, 100, 10);

// 5. Size of the approval queue.
const callsPerDay = 100000 * 12;
for (const perMille of [5, 20]) { // tenths of a percent: 0.5 and 2.0
  const held = Math.floor((callsPerDay * perMille) / 1000);
  const hoursX100 = Math.floor((held * 90 * 100) / 3600); // review hours, in hundredths
  const reviewers = Math.floor((hoursX100 * 10 + 48 * 100 - 1) / (48 * 100)); // 4.8 productive hours is 48 tenths
  console.log(`${(perMille / 10).toFixed(1)}% held: ${held} reviews a day, ${Math.floor(hoursX100 / 100)} hours, ${reviewers} reviewers`);
}

// 6. Kill switch: a flag the gateway reads on every call.
const killed = new Set();
for (const step of ["call", "kill agent-17", "call"]) {
  if (step.startsWith("kill")) {
    killed.add(step.split(" ")[1]);
    console.log("kill switch set for agent-17");
  } else {
    console.log(`agent-17 call: ${killed.has("agent-17") ? "refused, agent disabled" : "checked by policy"}`);
  }
}
