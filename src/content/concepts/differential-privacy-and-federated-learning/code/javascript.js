// Federated averaging and one differentially private SGD step, on fixed numbers so that the output is the same every run.

// 1. FederatedAveraging: the server averages client models weighted by how many examples each client has.
const clients = [[600, [1.0, 2.0]], [300, [2.0, 0.0]], [100, [4.0, 8.0]]];
const total = clients.reduce((acc, [n]) => acc + n, 0);
const weighted = [0, 1].map((i) => clients.reduce((acc, [n, w]) => acc + n * w[i], 0) / total);
const plain = [0, 1].map((i) => clients.reduce((acc, [, w]) => acc + w[i], 0) / clients.length);
console.log("weighted average " + weighted.map((x) => x.toFixed(3)).join(", "));
console.log("plain average " + plain.map((x) => x.toFixed(3)).join(", "));

// Local updates per round: u = E * n_k / B (the paper's Table 2 uses E = 20, B = 10, 600 examples per client).
const E = 20, B = 10, N_K = 600;
console.log(`local updates per round ${Math.floor((E * N_K) / B)}`);
const fedsgdRounds = 626, fedavgRounds = 18; // rounds to 99% on MNIST (IID), from the paper's Table 2
console.log(`rounds ${fedsgdRounds} against ${fedavgRounds}, ${(fedsgdRounds / fedavgRounds).toFixed(1)}x fewer`);

// 2. Clipping: each per-example gradient is scaled to norm at most C.
const clip = 1.0;
const grads = [[3.0, 4.0], [0.3, 0.4], [6.0, 8.0]];
const clipped = [];
for (const g of grads) {
  const norm = Math.sqrt(g.reduce((acc, x) => acc + x * x, 0));
  const scale = 1 / Math.max(1.0, norm / clip);
  clipped.push(g.map((x) => x * scale));
  console.log(`gradient norm ${norm.toFixed(1)} -> scale ${scale.toFixed(2)} -> ` + g.map((x) => (x * scale).toFixed(2)).join(", "));
}
const summed = [0, 1].map((i) => clipped.reduce((acc, c) => acc + c[i], 0));
console.log("sum of clipped gradients " + summed.map((x) => x.toFixed(2)).join(", "));

// 3. Noise scale: the Gaussian noise added to the sum has standard deviation sigma * C; the average divides by the lot size.
const SIGMA = 4.0, C = 4.0, LOT = 600, STEPS = 10000, Q = 0.01;
const stdSum = SIGMA * C;
const stdAvg = stdSum / LOT;
console.log(`noise std on the sum ${stdSum.toFixed(1)}, after dividing by the lot size ${LOT}: ${stdAvg.toFixed(3)}`);

// Toy signal to noise: assume 100000 parameters and example gradients of norm 4 that all point the same way.
const D = 100000, G = 4.0;
const ratio = (stdSum * Math.sqrt(D)) / (LOT * Math.min(G, C));
console.log(`noise to signal per step ${ratio.toFixed(2)}, after ${STEPS} steps ${(ratio / Math.sqrt(STEPS)).toFixed(3)}`);

// 4. Privacy cost grows like q * sqrt(T) / sigma (Theorem 1 of the paper, constants unknown): an index, not an epsilon.
const index = (q, t, sigma) => (q * Math.sqrt(t)) / sigma / ((0.01 * Math.sqrt(10000)) / 4.0);

console.log(`cost index ${index(Q, STEPS, SIGMA).toFixed(2)} at ${STEPS} steps, ${index(Q, 4 * STEPS, SIGMA).toFixed(2)} at ${4 * STEPS} steps`);
console.log(`paper epsilon 1.26 at 100 epochs, 2.55 at 400 epochs: ratio ${(2.55 / 1.26).toFixed(2)}`);
console.log(`paper, strong composition 9.34 against moments accountant 1.26: ${(9.34 / 1.26).toFixed(1)}x`);
