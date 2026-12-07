// Lock striping and false sharing: fixed calculations, no real threads and no clock, so every run prints the same numbers.
// We never measure speed. We count how many operations would have to wait for each other (same stripe, same cache line).
// Look for: more stripes cut collisions but never to zero; sharded counters remove shared writes but make reads a combine step;
// padding removes false sharing; locking stripes in a fixed order removes the deadlock pairs.
const K = 24; // keyed operations, one per key "user:1" .. "user:24"
const keys = Array.from({ length: K }, (_, i) => `user:${i + 1}`);

// A small, fixed string hash so every language agrees on it (a real map uses a stronger one).
function hash(s) {
  let h = 7;
  for (const ch of s) h = (h * 31 + ch.charCodeAt(0)) % 1000003;
  return h;
}
const stripeOf = (key, stripes) => hash(key) % stripes;
const hundredths = (n) => `${Math.floor(n / 100)}.${String(n % 100).padStart(2, '0')}`;

console.log('== 1. One lock vs N stripes: 24 operations on 24 different keys arrive together');
for (const stripes of [1, 2, 4, 8, 16]) {
  const load = Array(stripes).fill(0);
  for (const k of keys) load[stripeOf(k, stripes)]++;
  const busiest = Math.max(...load);
  let pairs = 0;
  for (const c of load) pairs += (c * (c - 1)) / 2;
  const speedup = Math.floor((K * 100) / busiest);
  console.log(`stripes=${String(stripes).padEnd(3)} busiest=${String(busiest).padEnd(3)} colliding pairs=${String(pairs).padEnd(4)} best-case speedup=${hundredths(speedup)}x`);
}
const load8 = Array(8).fill(0);
for (const k of keys) load8[stripeOf(k, 8)]++;
console.log(`loads with 8 stripes: ${load8.join(',')}`);
console.log('get/put on one key takes 1 lock; size() over 8 stripes takes 8 locks, in index order 0..7');

console.log('== 2. Counter: 8 threads x 1000 increments');
const T = 8, N = 1000;
let shared = 0, sharedWrites = 0;
for (let t = 0; t < T; t++) for (let n = 0; n < N; n++) { shared++; sharedWrites++; }
console.log(`one shared cell: writes to the shared cell=${sharedWrites} total=${shared}`);
const cells = Array(T).fill(0);
let ownWrites = 0;
for (let t = 0; t < T; t++) for (let n = 0; n < N; n++) { cells[t]++; ownWrites++; }
let combined = 0, combineReads = 0;
for (const c of cells) { combined += c; combineReads++; }
console.log(`per-thread cells: writes to a shared cell=0 own-cell writes=${ownWrites} combine reads=${combineReads} total=${combined}`);

console.log('== 3. False sharing: 8 threads each own one 8-byte counter, cache line = 64 bytes');
const LINE = 64;
for (const stride of [8, 16, 32, 64]) {
  const onLine = new Map();
  for (let t = 0; t < T; t++) {
    const line = Math.floor((t * stride) / LINE);
    onLine.set(line, (onLine.get(line) ?? 0) + 1);
  }
  let sharing = 0, invalidations = 0;
  for (const c of onLine.values()) if (c > 1) { sharing += c; invalidations += c * N * (c - 1); }
  console.log(`stride=${String(stride).padEnd(3)} bytes: lines used=${onLine.size} threads sharing a line=${sharing} worst-case invalidations=${invalidations}`);
}

console.log('== 4. Transfers lock two stripes (8 stripes): lock order and deadlock');
const transfers = [['user:1', 'user:2'], ['user:2', 'user:1'], ['user:3', 'user:9'], ['user:9', 'user:3'], ['user:4', 'user:5'], ['user:5', 'user:6'], ['user:7', 'user:8'], ['user:8', 'user:7']];
const first = (t, sorted) => {
  const a = stripeOf(t[0], 8), b = stripeOf(t[1], 8);
  return sorted ? [Math.min(a, b), Math.max(a, b)] : [a, b];
};
let sameStripe = 0;
for (const t of transfers) if (stripeOf(t[0], 8) === stripeOf(t[1], 8)) sameStripe++;
for (const sorted of [false, true]) {
  let bad = 0;
  for (let i = 0; i < transfers.length; i++) for (let j = i + 1; j < transfers.length; j++) {
    const [a1, a2] = first(transfers[i], sorted), [b1, b2] = first(transfers[j], sorted);
    if (a1 !== a2 && a1 === b2 && a2 === b1) bad++;
  }
  console.log(`${sorted ? 'ascending stripe order' : 'argument order        '}: deadlock-prone pairs=${bad}`);
}
console.log(`transfers whose two keys share one stripe=${sameStripe}`);
