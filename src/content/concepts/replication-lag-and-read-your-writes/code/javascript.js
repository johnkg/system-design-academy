// A primary, one lagging replica and a router, simulated in 100 ms steps with fixed numbers so that the output is the same every run.
const STEPS = 900; // 90 seconds
const APPLY = 10; // records the replica applies per step (100 per second)
const BYTES_PER_RECORD = 200; // illustrative size of one log record
const READS_PER_STEP = 10; // one read by the user who just wrote, nine by other users
const MAX_LAG_MS = 1000; // lag-aware routing skips a replica that is more than this far behind

function writesIn(step) {
  return step >= 300 && step < 400 ? 15 : 8; // a 10 second burst of 150 records per second on top of 80
}

const MODES = ["replica only", "lag aware 1000 ms", "session token"];
const stale = Object.fromEntries(MODES.map((m) => [m, 0]));
const primary = Object.fromEntries(MODES.map((m) => [m, 0]));
let lsn = 0; // position of the primary log
let applied = 0; // position the replica has applied
let peakBacklog = 0;
let peakLagMs = 0;
let behindSteps = 0;
let caughtUpAt = 0;

for (let step = 0; step < STEPS; step++) {
  const token = lsn; // the user's last write is the newest record
  applied = Math.min(lsn, applied + APPLY);
  const backlog = lsn - applied;
  const lagMs = Math.floor((backlog * 100) / APPLY); // time the replica needs to clear its backlog
  if (backlog > 0) {
    behindSteps++;
    caughtUpAt = step + 1;
  }
  peakBacklog = Math.max(peakBacklog, backlog);
  peakLagMs = Math.max(peakLagMs, lagMs);

  if (applied < token) stale["replica only"]++;
  if (lagMs > MAX_LAG_MS) primary["lag aware 1000 ms"]++;
  else if (applied < token) stale["lag aware 1000 ms"]++;
  if (applied < token) primary["session token"]++;
  lsn += writesIn(step);
}

console.log(`peak backlog ${peakBacklog} records = ${peakBacklog * BYTES_PER_RECORD} bytes, peak lag ${(peakLagMs / 1000).toFixed(1)} s`);
console.log(`replica behind in ${behindSteps} of ${STEPS} steps, caught up at ${(caughtUpAt / 10).toFixed(1)} s`);
for (const m of MODES) {
  const stalePct = (100 * stale[m]) / STEPS;
  const primaryPct = (100 * primary[m]) / (STEPS * READS_PER_STEP);
  console.log(`${m}: stale ${stale[m]} of ${STEPS} own-write reads (${stalePct.toFixed(1)}%), primary serves ${primaryPct.toFixed(1)}% of all reads`);
}
