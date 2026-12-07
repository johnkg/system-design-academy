// Cells and shuffle sharding with fixed toy numbers: 1000 customers, no randomness.
const CUSTOMERS = 1000;
const hash = (id) => (id * 2654435761) % 4294967296;
const cellOf = (id, cells) => Math.floor(hash(id) / 65536) % cells;
const countIn = (cells, cell) => {
  let n = 0;
  for (let id = 0; id < CUSTOMERS; id++) if (cellOf(id, cells) === cell) n++;
  return n;
};

// 1. One cell fails: the customers mapped to it are affected, the others are not.
for (const cells of [1, 2, 4, 8, 16]) {
  const hit = countIn(cells, 0);
  console.log(`cells ${cells}: cell 0 fails, ${hit} of ${CUSTOMERS} customers affected (${(hit / CUSTOMERS).toFixed(3)})`);
}

// 2. A bad version that breaks its cell, rolled out to 8 cells.
const first = countIn(8, 0);
console.log(`bad deploy, all at once: ${CUSTOMERS} affected; one cell first: ${first} affected, deploy stops`);

// 3. Cost of duplicated capacity: demand 800 units, 100 per worker, 25% headroom, 1 spare worker per cell.
const demand = 800;
for (const cells of [1, 2, 4, 8, 16]) {
  const a = demand * 125;
  const b = cells * 100 * 100;
  const perCell = Math.floor((a + b - 1) / b) + 1;
  console.log(`cells ${cells}: ${perCell} workers per cell, ${perCell * cells} workers in total`);
}

// 4. Shuffle sharding: 8 workers, each customer gets a shard of 2.
const choose = (n, k) => {
  let r = 1;
  for (let i = 1; i <= k; i++) r = (r * (n - k + i)) / i;
  return r;
};
const shards = choose(8, 2);
const overlap = 1 - choose(6, 2) / shards;
console.log(`8 workers, shard of 2: ${shards} shards, two customers share both workers with probability ${(1 / shards).toFixed(3)}, share at least one with ${overlap.toFixed(3)}`);
console.log(`100 workers, shard of 5: ${choose(100, 5)} shards`);

// 5. A poison-pill request from one customer kills every worker it reaches (expected values over 999 other customers).
console.log(`poison pill, 8 cells: ${countIn(8, 0)} customers in its cell lose service`);
console.log(`poison pill, shuffle sharding: ${(999 * (1 / shards)).toFixed(3)} others lose all workers, ${(999 * overlap).toFixed(3)} others lose at least one`);
