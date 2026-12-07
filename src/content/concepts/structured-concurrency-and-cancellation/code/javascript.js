// Structured concurrency and cancellation: a deterministic simulation on a VIRTUAL clock (plain numbers, no real timers).
// A parent starts three child tasks. Each task is a list of steps; the end of a step is an await point where it may check the cancel token.
// Look for: fire-and-forget leaves orphan work and unseen errors; a scope that never checks the token waits for everything;
// a scope with checks stops at the next await point, runs cleanup, and leaves no orphan.
const CLEANUP = 10; // virtual ms of cleanup a cancelled task runs (closing a connection, releasing a lock)
const NONE = 1000000; // "never" on the virtual clock
const TASKS = [
  { name: 'profile', steps: [20, 20, 20], fails: false },
  { name: 'orders', steps: [25, 25], fails: true },
  { name: 'recs', steps: [40, 40, 40, 40], fails: false },
];

// mode: 'loose' (fire and forget), 'scope' (scope waits, tasks never check the token), 'checked' (scope plus token checks)
function simulate(mode, fail, deadline) {
  const total = (t) => t.steps.reduce((a, b) => a + b, 0);
  const failAt = fail ? total(TASKS[1]) : NONE;
  const signal = Math.min(failAt, deadline); // when the parent decides to stop: first failure or the deadline
  const rows = TASKS.map((t) => {
    const ends = [];
    t.steps.reduce((acc, s) => { ends.push(acc + s); return acc + s; }, 0);
    let workEnd = total(t), status = t.fails && fail ? 'failed' : 'done';
    if (mode === 'checked') {
      // the token is checked before each step after the first, so the last boundary never checks
      for (let k = 0; k < ends.length - 1; k++) {
        if (ends[k] >= signal) { workEnd = ends[k]; status = 'cancelled'; break; }
      }
    }
    return { workEnd, status, end: status === 'cancelled' ? workEnd + CLEANUP : workEnd };
  });
  const lastEnd = Math.max(...rows.map((r) => r.end));
  const exit = mode === 'loose' && signal !== NONE ? signal : lastEnd;
  let orphan = 0, unseen = 0, wasted = 0;
  for (const r of rows) {
    if (mode === 'loose') {
      orphan += Math.max(0, r.workEnd - exit);
      if (r.status === 'failed' && r.end > exit) unseen++;
    }
    if (signal !== NONE) wasted += Math.max(0, r.workEnd - signal);
  }
  const cancelled = rows.filter((r) => r.status === 'cancelled').length;
  return { exit, lastEnd, orphan, wasted, cancelled, unseen };
}

const pad = (s, n) => String(s).padEnd(n);
const cases = [
  ['orders fails at 50, no deadline', true, NONE],
  ['nothing fails, deadline 100', false, 100],
  ['orders fails at 50, deadline 40', true, 40],
  ['nothing fails, no deadline', false, NONE],
];
for (const [label, fail, deadline] of cases) {
  console.log(`== ${label}`);
  for (const mode of ['loose', 'scope', 'checked']) {
    const r = simulate(mode, fail, deadline);
    console.log(`${pad(mode, 8)} parent exits=${pad(r.exit, 4)} last work ends=${pad(r.lastEnd, 4)} orphan work=${pad(r.orphan, 4)} work after stop=${pad(r.wasted, 4)} cancelled=${r.cancelled} unseen errors=${r.unseen}`);
  }
}

// The real shape in JavaScript. There is no built-in task scope, so this small helper makes one: it waits for every child
// before it returns, and the first real failure aborts the shared signal so the siblings can stop at their next await.
async function withScope(body) {
  const ctl = new AbortController();
  const children = [];
  const spawn = (fn) => {
    const p = fn(ctl.signal).catch((e) => { if (!ctl.signal.aborted) ctl.abort(e); throw e; });
    p.catch(() => {}); // the scope reads the outcome below, so this is not an unhandled rejection
    children.push(p);
  };
  try { await body(spawn, ctl.signal); } catch (e) { ctl.abort(e); }
  await Promise.allSettled(children); // never return while a child is still running
  if (ctl.signal.aborted) throw ctl.signal.reason;
}

async function selfCheck() {
  let steps = 0;
  try {
    await withScope(async (spawn, signal) => {
      spawn(async () => { for (let i = 0; i < 5; i++) { await Promise.resolve(); signal.throwIfAborted(); steps++; } });
      spawn(async () => { await Promise.resolve(); throw new Error('boom'); });
    });
    throw new Error('scope should have thrown');
  } catch (e) {
    if (e.message !== 'boom' || steps >= 5) throw new Error('scope did not cancel the sibling');
  }
}
selfCheck();
