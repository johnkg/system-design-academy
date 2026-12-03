// A trace as spans with tokens, latency and cost, the compounding of per-step reliability and a sampled eval set, on fixed numbers so that the output is the same every run.

// Prices in micro-dollars per token (illustrative).
const PRICE_IN = 3, PRICE_OUT = 15;

const SPANS = [
  // name, kind, latency in ms, input tokens, output tokens
  ["retrieve_order", "retrieval", 120, 0, 0],
  ["llm_plan", "model", 900, 1800, 150],
  ["refund_tool", "tool", 200, 0, 0],
  ["llm_answer", "model", 1100, 2300, 220],
];

let totalMs = 0, totalCost = 0;
const costs = {};
for (const [name, kind, ms, tin, tout] of SPANS) {
  const cost = tin * PRICE_IN + tout * PRICE_OUT;
  costs[name] = cost;
  totalMs += ms;
  totalCost += cost;
  console.log(`${name} (${kind}): ${ms} ms, ${tin} in, ${tout} out, ${cost} micro-dollars`);
}
console.log(`run: ${totalMs} ms, ${totalCost} micro-dollars`);
console.log(`llm_answer share of cost: ${((100 * costs["llm_answer"]) / totalCost).toFixed(1)} percent`);

// Compounding, assuming every step and every run is independent.
const p = 0.95, n = 10, k = 8;
const oneRun = p ** n;
console.log(`per-step ${p.toFixed(2)}, steps ${n}: one run succeeds ${oneRun.toFixed(3)}`);
console.log(`all ${k} runs (pass^k): ${(oneRun ** k).toFixed(3)}`);
console.log(`at least one of ${k} (pass@k): ${(1 - (1 - oneRun) ** k).toFixed(3)}`);

// Sampling production traces into an eval set.
const traces = 5000, flagged = 150, randomPercent = 2;
const randomSlice = Math.floor(((traces - flagged) * randomPercent) / 100);
console.log(`candidates: ${flagged} flagged + ${randomSlice} random = ${flagged + randomSlice}`);
