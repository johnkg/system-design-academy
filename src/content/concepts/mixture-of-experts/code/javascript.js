// Top-k routing for a mixture-of-experts layer, on fixed scores so that the output is the same every run.
const SCORES = [2.0, 1.0, 0.1, -1.0];
const K = 2;

function topKWeights(scores, k) {
  const order = scores.map((_, i) => i).sort((a, b) => scores[b] - scores[a]).slice(0, k); // the k highest scores
  const exps = order.map((i) => Math.exp(scores[i])); // softmax over only the chosen scores
  const total = exps.reduce((a, b) => a + b, 0);
  return [order, exps.map((e) => e / total)];
}

const [chosen, weights] = topKWeights(SCORES, K);
console.log("token 1 goes to " + chosen.map((i, n) => `expert ${i} (weight ${weights[n].toFixed(3)})`).join(", "));

const BATCH = [ // router scores for 8 tokens and 4 experts
  [2.0, 1.0, 0.1, -1.0], [1.5, 0.2, 1.1, -0.5], [0.3, 2.2, 0.1, 0.0], [1.8, 0.9, -0.2, 0.4],
  [2.4, -0.3, 0.5, 0.1], [0.2, 0.1, 1.9, 1.4], [1.1, 1.0, 0.9, 0.8], [2.0, 0.4, 0.3, 1.2],
];
const load = [0, 0, 0, 0];
for (const row of BATCH) {
  const [picked] = topKWeights(row, K);
  for (const i of picked) load[i] += 1;
}
console.log("load per expert: " + load.join(", "));

for (const capacityFactor of [1.0, 1.5]) {
  const capacity = Math.floor((BATCH.length * K / load.length) * capacityFactor); // slots per expert
  const dropped = load.reduce((a, n) => a + Math.max(0, n - capacity), 0);
  console.log(`capacity factor ${capacityFactor.toFixed(1)}: ${capacity} slots per expert, ${dropped} routed tokens dropped`);
}
