// A confidence gate with its cost, and a write action that runs once, in JavaScript.
// Bands of questions by the assistant's confidence: [lowest confidence in hundredths, questions, percent answered correctly].
const BANDS = [[90, 400, 97], [70, 300, 85], [50, 200, 60], [0, 100, 25]];
const WRONG_COST = 15, HANDOFF_COST = 4; // dollars for a wrong answer shown to a customer, and for a hand-off to a person
const sum = (xs) => xs.reduce((a, b) => a + b, 0);

function runGate(threshold) {
  const kept = BANDS.filter(([low]) => low >= threshold);
  const answered = sum(kept.map(([, q]) => q));
  const correct = sum(kept.map(([, q, pct]) => Math.floor((q * pct) / 100)));
  const total = sum(BANDS.map(([, q]) => q));
  const wrong = answered - correct, handed = total - answered;
  return [answered, wrong, handed, wrong * WRONG_COST + handed * HANDOFF_COST];
}

console.log(`per ${sum(BANDS.map(([, q]) => q))} conversations: a wrong answer costs $${WRONG_COST}, a hand-off costs $${HANDOFF_COST}`);
let best = null;
for (const [label, threshold] of [["no gate", 0], ["gate 0.5", 50], ["gate 0.7", 70], ["gate 0.9", 90]]) {
  const [answered, wrong, handed, cost] = runGate(threshold);
  console.log(`${label}: answered ${answered}, wrong ${wrong}, handed to a human ${handed}, cost $${cost}`);
  if (best === null || cost < best[1]) best = [label, cost];
}
console.log(`cheapest: ${best[0]} at $${best[1]}`);

// A write action runs once, even if the model or the network retries the call.
const done = new Map();

function startReturn(order, key) {
  if (done.has(key)) return `return for order ${order}: already started, nothing repeated`;
  done.set(key, order);
  return `return for order ${order}: started`;
}

console.log(startReturn(4821, "k-1"));
console.log(startReturn(4821, "k-1"));
