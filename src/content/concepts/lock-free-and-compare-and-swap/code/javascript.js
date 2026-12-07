// Lock-free and compare-and-swap: a tiny deterministic scheduler runs EVERY interleaving of the threads' steps.
// There are no real threads and no clock: a step is one indivisible action, and between two steps any other runnable thread may go first.
// Look for: a CAS retry loop is correct in every schedule but pays in failed swaps as threads are added, one thread can lose
// several times in a row while the others finish, and a plain CAS cannot tell A, B, A from "nothing changed" (the ABA problem).
// Real JavaScript runs one thread at a time; real CAS there is Atomics.compareExchange on a SharedArrayBuffer between workers.

// ---- Part 1: a shared counter. R read into a private copy, C compare-and-swap copy -> copy+1 (retry on failure),
// ---- L lock, W write copy+1, U unlock.
const COUNTER = { lock: ['L', 'R', 'W', 'U'], cas: ['R', 'C'] };

function counterProgram(variant, iters) {
  let ops = [];
  for (let i = 0; i < iters; i++) ops = ops.concat(COUNTER[variant]);
  return ops;
}

function counterRunnable(st, prog, i) {
  if (st.pc[i] >= prog.length) return false;
  return !(prog[st.pc[i]] === 'L' && st.owner !== -1);
}

// Executes one step of thread i and returns the new state (the old one is left alone).
function counterStep(st, prog, i) {
  const s = { shared: st.shared, owner: st.owner, pc: st.pc.slice(), tmp: st.tmp.slice(), fails: st.fails.slice() };
  const op = prog[s.pc[i]];
  s.pc[i]++;
  if (op === 'R') s.tmp[i] = s.shared;
  else if (op === 'W') s.shared = s.tmp[i] + 1;
  else if (op === 'L') s.owner = i;
  else if (op === 'U') s.owner = -1;
  else if (op === 'C') {
    if (s.shared === s.tmp[i]) s.shared = s.tmp[i] + 1;
    else { s.pc[i] -= 2; s.fails[i]++; }
  }
  return s;
}

// Depth-first walk over every schedule. Counts schedules, wrong totals, and the worst retry cost seen.
function exploreCounter(variant, threads, iters) {
  const prog = counterProgram(variant, iters);
  const expected = threads * iters;
  const start = { shared: 0, owner: -1, pc: Array(threads).fill(0), tmp: Array(threads).fill(0), fails: Array(threads).fill(0) };
  const r = { total: 0, wrong: 0, worstFails: 0, worstOne: 0 };
  function walk(st) {
    const ready = [];
    for (let i = 0; i < threads; i++) if (counterRunnable(st, prog, i)) ready.push(i);
    if (ready.length === 0) {
      r.total++;
      if (st.shared !== expected) r.wrong++;
      const sum = st.fails.reduce((a, b) => a + b, 0);
      if (sum > r.worstFails) r.worstFails = sum;
      const one = Math.max(...st.fails);
      if (one > r.worstOne) r.worstOne = one;
      return;
    }
    for (const i of ready) walk(counterStep(st, prog, i));
  }
  walk(start);
  return r;
}

// ---- Part 2: the ABA problem on a stack of nodes 1, 2, 3 (node 1 on top, 0 means none).
// Thread 0 pops once: R reads top and its next node, C swaps top to that next node only if top is still the same
// (and, for the tagged variant, only if the version counter is also unchanged).
// Thread 1 pops twice (P, P) and then pushes back the first node it popped (H).
// Three nodes, one pop by thread 0, two pops and one push by thread 1: exactly 1 node should remain.
const ABA_PROGS = [['R', 'C'], ['P', 'P', 'H']];

function stackStep(st, tagged, t) {
  const s = { top: st.top, ver: st.ver, next: st.next.slice(), pc: st.pc.slice(), tmp: st.tmp.slice(), popped: st.popped.slice(), fails: st.fails };
  const op = ABA_PROGS[t][s.pc[t]];
  s.pc[t]++;
  if (op === 'R') s.tmp = [s.top, s.next[s.top], s.ver];
  else if (op === 'C') {
    if (s.top === s.tmp[0] && (!tagged || s.ver === s.tmp[2])) { s.top = s.tmp[1]; s.ver++; }
    else { s.pc[t] -= 2; s.fails++; }
  }
  else if (op === 'P') { if (s.top !== 0) { s.popped.push(s.top); s.top = s.next[s.top]; s.ver++; } }
  else if (op === 'H') { if (s.popped.length > 0) { const n = s.popped[0]; s.next[n] = s.top; s.top = n; s.ver++; } }
  return s;
}

function stackLength(st) {
  let n = 0, at = st.top;
  while (at !== 0 && n < 10) { n++; at = st.next[at]; }
  return n;
}

function exploreStack(tagged) {
  const start = { top: 1, ver: 0, next: [0, 2, 3, 0], pc: [0, 0], tmp: [0, 0, 0], popped: [], fails: 0 };
  const r = { total: 0, wrong: 0, example: '-', failedSwaps: 0 };
  const trail = [];
  function walk(st) {
    const ready = [];
    for (let t = 0; t < 2; t++) if (st.pc[t] < ABA_PROGS[t].length) ready.push(t);
    if (ready.length === 0) {
      r.total++;
      r.failedSwaps += st.fails;
      if (stackLength(st) !== 1) { r.wrong++; if (r.example === '-') r.example = trail.join(''); }
      return;
    }
    for (const t of ready) { trail.push(t); walk(stackStep(st, tagged, t)); trail.pop(); }
  }
  walk(start);
  return r;
}

const pad = (s, n) => String(s).padEnd(n);
console.log('== counter: every thread adds 1 per increment, so the total must equal threads x increments');
for (const [threads, iters] of [[2, 1], [3, 1], [2, 2]]) {
  console.log(`-- ${threads} threads x ${iters} increments`);
  for (const variant of ['lock', 'cas']) {
    const r = exploreCounter(variant, threads, iters);
    console.log(`${pad(variant, 5)} interleavings=${pad(r.total, 6)} wrong=${pad(r.wrong, 4)} worst failed swaps=${pad(r.worstFails, 3)} worst for one thread=${r.worstOne}`);
  }
}
console.log('== ABA: stack 1,2,3 on top to bottom; exactly 1 node should remain');
for (const tagged of [false, true]) {
  const r = exploreStack(tagged);
  console.log(`${pad(tagged ? 'tagged' : 'plain', 6)} interleavings=${pad(r.total, 4)} wrong=${pad(r.wrong, 3)} failed swaps=${pad(r.failedSwaps, 3)} first bad schedule=${r.example}`);
}
