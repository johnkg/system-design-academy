// Universal scalability law toy model with fixed example parameters (not a measurement of any system). No randomness.
const f3 = (x) => x.toFixed(3);
const SIGMA = 0.05;   // contention: share of work that is serialised
const KAPPA = 0.001;  // coherency: cost of pairwise coordination
const BASE = 1000;    // requests per second on one node (example)

const amdahl = (n, s) => 1 / (s + (1 - s) / n);
const usl = (n, s, k) => n / (1 + s * (n - 1) + k * n * (n - 1));

// 1. Capacity C(n) for a few node counts, against Amdahl (kappa = 0) and the ideal line.
for (const n of [1, 2, 4, 8, 16, 32, 64, 128]) {
  console.log(`n ${n}: ideal ${f3(n)}, amdahl ${f3(amdahl(n, SIGMA))}, usl ${f3(usl(n, SIGMA, KAPPA))}, requests per second ${f3(BASE * usl(n, SIGMA, KAPPA))}`);
}

// 2. Amdahl ceiling and the peak of the full law.
const peak = Math.sqrt((1 - SIGMA) / KAPPA);
const lo = Math.floor(peak), hi = lo + 1;
const best = usl(lo, SIGMA, KAPPA) >= usl(hi, SIGMA, KAPPA) ? lo : hi;
console.log(`amdahl ceiling ${f3(1 / SIGMA)}, peak n* ${f3(peak)}, best whole node count ${best} with C ${f3(usl(best, SIGMA, KAPPA))}`);

// 3. Fit sigma and kappa from measured throughput at n = 1, 4 and 16 (rounded to whole requests per second).
const measured = new Map([1, 4, 16].map((n) => [n, Math.floor(BASE * usl(n, SIGMA, KAPPA) + 0.5)]));
console.log(`measured: ${[...measured].map(([n, x]) => `n ${n} = ${x}`).join(', ')}`);
// With y = n / C - 1 we have y / (n - 1) = sigma + kappa n, a straight line in n.
const point = (n) => (n / (measured.get(n) / measured.get(1)) - 1) / (n - 1);
const kappaFit = (point(16) - point(4)) / (16 - 4);
const sigmaFit = point(4) - kappaFit * 4;
console.log(`fitted sigma ${f3(sigmaFit)}, kappa ${f3(kappaFit)}, peak n* ${f3(Math.sqrt((1 - sigmaFit) / kappaFit))}`);

// 4. Design response: split one coordination group of 64 nodes into 4 independent shards of 16.
const one = BASE * usl(64, SIGMA, KAPPA);
const four = 4 * BASE * usl(16, SIGMA, KAPPA);
console.log(`one group of 64: ${f3(one)} requests per second; 4 shards of 16: ${f3(four)} requests per second`);
