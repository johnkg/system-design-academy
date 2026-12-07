// Memory model and visibility: a tiny deterministic scheduler runs EVERY order of the threads' steps (no real threads, no clock).
// Each thread has a private cache. A plain write lands in the writer's cache first and reaches shared memory later,
// as a separate step that may happen in any order. A plain read fills the cache once and then reuses that copy.
// Look for: plain code shows stale and out-of-order values in many schedules; a volatile write/read or a lock
// removes them in every schedule. Lowercase letters in a schedule are writes reaching memory (f = flag, d = data).
// Variables: 0 is the flag (stop, ready or instance), 1 is the data. Empty cache slot = -1.
const SCENARIOS = {
  stop: {
    main: { plain: [['w', 0, 1]], volatile: [['v', 0, 1]], lock: [['L'], ['w', 0, 1], ['U']] },
    other: {
      plain: [['rE', 0], ['rE', 0], ['rE', 0]],
      volatile: [['qE', 0], ['qE', 0], ['qE', 0]],
      lock: [['L'], ['rE', 0], ['U'], ['L'], ['rE', 0], ['U'], ['L'], ['rE', 0], ['U']],
    },
  },
  publish: {
    main: {
      plain: [['w', 1, 42], ['w', 0, 1]],
      volatile: [['w', 1, 42], ['v', 0, 1]],
      lock: [['L'], ['w', 1, 42], ['w', 0, 1], ['U']],
    },
    other: { plain: [['rZ', 0], ['r', 1]], volatile: [['qZ', 0], ['r', 1]], lock: [['L'], ['rZ', 0], ['r', 1], ['U']] },
  },
  dcl: {
    main: {
      plain: [['L'], ['w', 1, 42], ['w', 0, 1], ['U']],
      volatile: [['L'], ['w', 1, 42], ['v', 0, 1], ['U']],
      lock: [['L'], ['w', 1, 42], ['w', 0, 1], ['U']],
    },
    other: { plain: [['rZ', 0], ['r', 1]], volatile: [['qZ', 0], ['r', 1]], lock: [['L'], ['rZ', 0], ['r', 1], ['U']] },
  },
};

const clone = (st) => ({
  mem: st.mem.slice(), owner: st.owner, pc: st.pc.slice(),
  cache: st.cache.map((c) => c.slice()), pend: st.pend.map((p) => p.slice()), stale: st.stale, out: st.out,
});

function runnable(st, progs, i) {
  if (st.pc[i] >= progs[i].length) return false;
  return !(progs[i][st.pc[i]][0] === 'L' && st.owner !== -1);
}

function flushAll(s, i) {
  for (let x = 0; x < 2; x++) if (s.pend[i][x]) { s.mem[x] = s.cache[i][x]; s.pend[i][x] = false; }
}

// Executes one step of thread i and returns the new state (the old one is left alone).
function step(st, progs, i) {
  const s = clone(st);
  const [kind, x, val] = progs[i][s.pc[i]];
  s.pc[i]++;
  if (kind === 'L') { s.owner = i; s.cache[i] = [-1, -1]; }
  else if (kind === 'U') { flushAll(s, i); s.owner = -1; }
  else if (kind === 'w') { s.cache[i][x] = val; s.pend[i][x] = true; }
  else if (kind === 'v') { s.cache[i][x] = val; s.pend[i][x] = true; flushAll(s, i); }
  else {
    if (kind[0] === 'q' || s.cache[i][x] === -1) s.cache[i][x] = s.mem[x];
    const v = s.cache[i][x];
    if (v !== s.mem[x]) s.stale++;
    if (x === 1) s.out = v;
    if ((kind[1] === 'E' && v === 1) || (kind[1] === 'Z' && v === 0)) {
      s.pc[i] = progs[i].length;
      if (s.owner === i) s.owner = -1;
    }
  }
  return s;
}

// Plain writes reach memory one at a time, in any order: thread i publishes variable x.
function flush(st, i, x) {
  const s = clone(st);
  s.mem[x] = s.cache[i][x];
  s.pend[i][x] = false;
  return s;
}

// stop: how many reads were stale. publish and dcl: 0 reader saw nothing yet, 1 saw the data, 2 saw the flag but not the data.
function outcome(scenario, st) {
  if (scenario === 'stop') return st.stale;
  return st.out === -1 ? 0 : st.out === 42 ? 1 : 2;
}

// Depth-first walk over every schedule. Returns how many there were and how many ended with a bad result.
function explore(scenario, variant) {
  const progs = [SCENARIOS[scenario].main[variant], SCENARIOS[scenario].other[variant]];
  const start = { mem: [0, 0], owner: -1, pc: [0, 0], cache: [[-1, -1], [-1, -1]], pend: [[false, false], [false, false]], stale: 0, out: -1 };
  const r = { total: 0, bad: 0, example: '-' };
  const trail = [];
  function walk(st) {
    const moves = [];
    for (let i = 0; i < 2; i++) if (runnable(st, progs, i)) moves.push([i, -1]);
    for (let i = 0; i < 2; i++) for (let x = 0; x < 2; x++) if (st.pend[i][x]) moves.push([i, x]);
    if (moves.length === 0) {
      r.total++;
      const o = outcome(scenario, st);
      if (scenario === 'stop' ? o > 0 : o === 2) { r.bad++; if (r.example === '-') r.example = trail.join(''); }
      return;
    }
    for (const [i, x] of moves) {
      trail.push(x === -1 ? 'AB'[i] : 'fd'[x]);
      walk(x === -1 ? step(st, progs, i) : flush(st, i, x));
      trail.pop();
    }
  }
  walk(start);
  return r;
}

const pad = (s, n) => String(s).padEnd(n);
for (const scenario of ['stop', 'publish', 'dcl']) {
  console.log(`== ${scenario}`);
  for (const variant of ['plain', 'volatile', 'lock']) {
    const r = explore(scenario, variant);
    console.log(`${pad(variant, 9)} schedules=${pad(r.total, 6)} bad=${pad(r.bad, 6)} first bad schedule=${r.example}`);
  }
}
