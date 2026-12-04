// InfoNCE on a fixed tiny similarity matrix, with in-batch negatives, a temperature and a batch size sweep. Same numbers every run.

// Cosine similarity of 4 queries (rows) with 4 passages (columns). The positive for query i is passage i.
const S = [
  [0.80, 0.30, 0.10, 0.20],
  [0.25, 0.70, 0.60, 0.15], // passage 2 is a hard negative for query 1
  [0.05, 0.35, 0.75, 0.30],
  [0.20, 0.10, 0.40, 0.65],
];
const N = S.length;

function rowLoss(row, positive, temperature) {
  // cross entropy of picking the positive out of the row: -log softmax(row / temperature)[positive]
  const exps = row.map((s) => Math.exp(s / temperature));
  return -Math.log(exps[positive] / exps.reduce((a, b) => a + b, 0));
}

function batchLoss(matrix, temperature) {
  const rows = matrix.map((row, i) => rowLoss(row, i, temperature));
  return rows.reduce((a, b) => a + b, 0) / rows.length;
}

for (let i = 0; i < N; i++) {
  console.log(`query ${i}: loss ${rowLoss(S[i], i, 0.1).toFixed(3)} at temperature 0.1`);
}

for (const temperature of [0.05, 0.1, 0.5, 1.0]) {
  console.log(`mean loss at temperature ${temperature.toFixed(2)}: ${batchLoss(S, temperature).toFixed(3)}`);
}
console.log(`loss of a model that cannot tell passages apart, log N: ${Math.log(N).toFixed(3)}`);

// Symmetric version: average the loss over rows (query to passage) and columns (passage to query).
const transposed = S.map((_, i) => S.map((row) => row[i]));
const symmetric = (batchLoss(S, 0.1) + batchLoss(transposed, 0.1)) / 2;
console.log(`symmetric loss at temperature 0.1: ${symmetric.toFixed(3)}`);

// Batch size: positive similarity 0.8, every in-batch negative 0.3, temperature 0.1.
for (const batch of [2, 8, 32, 128]) {
  const row = [0.8, ...new Array(batch - 1).fill(0.3)];
  const loss = rowLoss(row, 0, 0.1);
  console.log(`batch ${batch}: loss ${loss.toFixed(3)}, probability on positive ${Math.exp(-loss).toFixed(3)}, log N ${Math.log(batch).toFixed(3)}`);
}

// One hard negative at 0.6 in a batch of 32.
const hardRow = [0.8, 0.6, ...new Array(30).fill(0.3)];
console.log(`batch 32 with one hard negative at 0.6: loss ${rowLoss(hardRow, 0, 0.1).toFixed(3)}`);
