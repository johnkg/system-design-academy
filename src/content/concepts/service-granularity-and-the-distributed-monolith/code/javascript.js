// A request that crosses k services in a row, and how often "independent" releases are really lockstep.
// Fixed toy numbers, no randomness.
const HOP_MS = 20;

// 1. Availability is p^k and latency adds up, if the services fail independently and every call is needed.
for (const p of [0.999, 0.99]) {
  for (const k of [1, 2, 5, 10, 20]) {
    console.log(`p ${p.toFixed(3)}, k ${k}: availability ${Math.pow(p, k).toFixed(3)}, latency ${k * HOP_MS} ms`);
  }
}

// 2. Change history of 100 changes over 6 services. A change always touches its own service;
// when (i * 37) % 100 < coupling it also needs a change in the next service, so both must ship together.
for (const coupling of [0, 10, 30, 60, 100]) {
  let lockstep = 0;
  let deploys = 0;
  for (let i = 0; i < 100; i++) {
    const together = (i * 37) % 100 < coupling;
    if (together) lockstep++;
    deploys += together ? 2 : 1;
  }
  console.log(`coupling ${coupling}: ${lockstep} of 100 changes lockstep, ${deploys} deploys, ${(deploys / 100).toFixed(3)} services per change`);
}

// 3. Merging: a chain of 5 services merged into 3, same per-service availability 0.999 and 20 ms per hop.
for (const k of [5, 3]) {
  console.log(`chain of ${k}: availability ${Math.pow(0.999, k).toFixed(3)}, latency ${k * HOP_MS} ms`);
}
