// Two-stage budget, recall of the best item and in-batch negatives with a logQ correction, on fixed numbers so that the output is the same every run.
const CATALOG = 10000000;
const COST_US = 50;         // illustrative ranker cost per item, in microseconds
const ANN_RECALL = 0.95;    // assumed chance that the index returns an item it should
const MEAN_RANK = 150.0;    // assumed: the best item's rank under the towers is exponential with this mean
const USER_TOWER_MS = 3.0;
const ANN_MS = 5.0;

console.log(`score every item: ${CATALOG} items x ${COST_US} us = ${((CATALOG * COST_US) / 1e6).toFixed(1)} s`);
for (const k of [100, 500, 2000]) {
  const rankerMs = (k * COST_US) / 1000;
  const totalMs = USER_TOWER_MS + ANN_MS + rankerMs;
  const tower = 1 - Math.exp(-k / MEAN_RANK);
  console.log(`K=${k}: ranker ${rankerMs.toFixed(1)} ms, total ${totalMs.toFixed(1)} ms, tower recall ${(tower * 100).toFixed(1)}%, best item kept ${(tower * ANN_RECALL * 100).toFixed(1)}%`);
}

// In-batch negatives: a batch of B user and item pairs gives a B x B score matrix.
const Q = [[1.0, 0.0], [0.8, 0.6], [0.0, 1.0], [0.6, 0.8]];
const P = [[0.9, 0.1], [0.7, 0.5], [0.1, 0.9], [0.5, 0.7]];
const POP = [0.4, 0.3, 0.2, 0.1]; // chance that each item is sampled into a batch
const B = Q.length;
const S = Q.map((q) => P.map((p) => q.reduce((acc, a, d) => acc + a * p[d], 0)));

function meanLoss(correct) {
  let total = 0;
  for (let i = 0; i < B; i++) {
    const logits = S[i].map((s, j) => s - (correct ? Math.log(POP[j]) : 0));
    const denom = logits.reduce((acc, z) => acc + Math.exp(z), 0);
    total += -Math.log(Math.exp(logits[i]) / denom);
  }
  return total / B;
}

console.log(`batch ${B}: ${B * B} scored pairs, ${B - 1} negatives per user`);
console.log("diagonal scores: " + S.map((row, i) => row[i].toFixed(2)).join(", "));
console.log(`in-batch loss ${meanLoss(false).toFixed(3)}, with logQ correction ${meanLoss(true).toFixed(3)}`);
