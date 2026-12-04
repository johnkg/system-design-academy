// A sharded counter, a write buffer and a HyperLogLog in JavaScript, all on deterministic data so the output is the same every run.
// Part 1 spreads one hot key over sub-counters, part 2 buffers increments before they reach the store,
// part 3 counts unique viewers with a small HyperLogLog, part 4 sizes the shards (the same arithmetic as the estimator).

const MOD = 2147483647, MULT = 16807; // a tiny deterministic random number generator (minstd), the same in every language
const SHARD_CAPACITY = 35000; // increments per second one store shard handles at about 70% busy (illustrative)

class Rng {
  constructor(seed) { this.state = seed; }
  next(n) { // an integer from 0 to n - 1
    this.state = (this.state * MULT) % MOD;
    return this.state % n;
  }
}

// Part 1: one hot key, written 10,000 times, on 1 counter and on 8 sub-counters
function spread(increments, subCounters) {
  const rng = new Rng(42);
  const shards = new Array(subCounters).fill(0); // each sub-counter lives on its own shard
  for (let i = 0; i < increments; i++) shards[rng.next(subCounters)]++;
  const sum = shards.reduce((a, b) => a + b, 0);
  console.log(`${subCounters} sub-counters: busiest ${Math.max(...shards)}, quietest ${Math.min(...shards)}, sum read from all shards ${sum}`);
}

spread(10000, 1);
spread(10000, 8);

// Part 2: 4 app servers buffer increments in memory and flush every 500
const SERVERS = 4, FLUSH_EVERY = 500, INCREMENTS = 10300;
const buffers = new Array(SERVERS).fill(0);
let storeWrites = 0;
for (let i = 0; i < INCREMENTS; i++) {
  const s = i % SERVERS;
  buffers[s]++;
  if (buffers[s] === FLUSH_EVERY) { // one write carries 500 increments
    storeWrites++;
    buffers[s] = 0;
  }
}
console.log(`buffered: ${INCREMENTS} increments became ${storeWrites} store writes, ${buffers.reduce((a, b) => a + b, 0)} still in memory`);

// Part 3: unique viewers with HyperLogLog, 1024 registers
const P = 10, M = 1024;

function hash32(text) { // FNV-1a, then the murmur3 finalizer to mix the bits
  let h = 2166136261;
  for (let i = 0; i < text.length; i++) h = Math.imul(h ^ text.charCodeAt(i), 16777619) >>> 0;
  h = (h ^ (h >>> 16)) >>> 0;
  h = Math.imul(h, 0x85ebca6b) >>> 0;
  h = (h ^ (h >>> 13)) >>> 0;
  h = Math.imul(h, 0xc2b2ae35) >>> 0;
  h = (h ^ (h >>> 16)) >>> 0;
  return h;
}

function add(registers, text) {
  const h = hash32(text);
  const index = h >>> (32 - P); // the top 10 bits pick a register
  const rest = h & ((1 << (32 - P)) - 1); // the other 22 bits give the run of leading zeros
  let rank = 1;
  while (rank <= 32 - P && ((rest >>> (32 - P - rank)) & 1) === 0) rank++;
  registers[index] = Math.max(registers[index], rank);
}

function estimate(registers) {
  const alpha = 0.7213 / (1 + 1.079 / M);
  let total = 0;
  for (const r of registers) total += Math.pow(2, -r);
  return Math.floor((alpha * M * M) / total + 0.5);
}

const merge = (a, b) => a.map((x, i) => Math.max(x, b[i]));

const regionA = new Array(M).fill(0), regionB = new Array(M).fill(0);
let views = 0;
for (let viewer = 0; viewer < 4000; viewer++) { // region A: viewers 0 to 3999, each watches 4 times
  for (let k = 0; k < 4; k++) { add(regionA, `viewer-${viewer}`); views++; }
}
for (let viewer = 2000; viewer < 5000; viewer++) { // region B: viewers 2000 to 4999, so 2000 viewers are in both
  for (let k = 0; k < 4; k++) { add(regionB, `viewer-${viewer}`); views++; }
}
const est = estimate(merge(regionA, regionB));
console.log(`views counted: ${views}, true unique viewers: 5000, HyperLogLog estimate: ${est} (${(((est - 5000) / 5000) * 100).toFixed(1)}%)`);
console.log(`adding the two regions' estimates gives ${estimate(regionA) + estimate(regionB)}, merging the registers gives ${est}`);

// Part 4: shards for 1,000,000 increments a second when one post gets 20% of them
const rps = 1000000, hotShare = 20;
const hot = Math.floor((rps * hotShare) / 100);
console.log(`hot key ${hot}/s needs ${Math.ceil(hot / SHARD_CAPACITY)} sub-counters, all traffic needs ${Math.ceil(rps / SHARD_CAPACITY)} shards`);
