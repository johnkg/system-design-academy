// A warm pool absorbing a burst, peak capacity from Little's law, an egress allow list with a credential broker,
// and a watchdog that kills runaway jobs, in JavaScript.
// All numbers are an example, not measurements.
const COLD_MS = 1500, WARM_MS = 150; // start time from a cold boot, and from a ready sandbox in the pool
const IDLE_CENTS_PER_DAY = 47; // cost of keeping one 1 GB sandbox ready for a day

function burst(pool, arrivals, refill, seconds) {
  // Each second: arrivals take ready sandboxes, the rest are cold starts, then the pool refills up to its size.
  let idle = pool, warm = 0, cold = 0;
  for (let i = 0; i < seconds; i++) {
    const hit = Math.min(idle, arrivals);
    warm += hit;
    cold += arrivals - hit;
    idle = Math.min(pool, idle - hit + refill);
  }
  return [warm, cold];
}

function report(pool, refill) {
  const [warm, cold] = burst(pool, 70, refill, 10);
  const total = warm + cold;
  const share = Math.floor((cold * 100 + Math.floor(total / 2)) / total);
  const avg = Math.floor((warm * WARM_MS + cold * COLD_MS + Math.floor(total / 2)) / total);
  console.log(`pool ${pool}, refill ${refill}/s: ${cold} cold of ${total} starts (${share}%), average start ${avg} ms, idle cost ${Math.floor((pool * IDLE_CENTS_PER_DAY + 50) / 100)} dollars a day`);
}

report(100, 40);
report(200, 40);
report(340, 40);
report(100, 70);

// Little's law: busy sandboxes = starts per second x seconds per job, plus headroom.
const peakStarts = 70, secondsEach = 8, headroomPercent = 25;
const busy = peakStarts * secondsEach;
console.log(`${peakStarts} starts/s x ${secondsEach} s = ${busy} busy sandboxes, capacity target ${Math.floor((busy * (100 + headroomPercent)) / 100)}`);

// Egress: allow list per tenant. The value is the credential the broker adds, or "" for none.
const ALLOW = { "pypi.org": "", "api.example.com": "example-api-token" };
const SANDBOX_ENV = ["PATH", "LANG", "HOME"];
const secretsInside = SANDBOX_ENV.filter((name) => name.includes("TOKEN") || name.includes("KEY")).length;
const requests = ["pypi.org", "api.example.com", "evil.example.net", "203.0.113.9"];
for (const host of requests) {
  if (host in ALLOW) {
    const note = ALLOW[host] ? `credential ${ALLOW[host]} added by the broker` : "no credential needed";
    console.log(`${host}: allowed, ${note}`);
  } else {
    console.log(`${host}: blocked`);
  }
}
console.log(`secrets inside the sandbox: ${secretsInside}`);

// Watchdog: limits are 10 CPU seconds (100 tenths) and 30 seconds of wall time. Rates are tenths of a CPU.
const CPU_LIMIT_TENTHS = 100, WALL_LIMIT = 30;
const jobs = [["tight loop", 20, 60], ["slow burn", 9, 60], ["sleeper", 0, 45], ["short task", 5, 8]];
for (const [name, rate, natural] of jobs) {
  const cpuAt = rate > 0 ? Math.floor((CPU_LIMIT_TENTHS + rate - 1) / rate) : 1000000;
  let reason, end;
  if (natural <= cpuAt && natural <= WALL_LIMIT) { reason = "finished"; end = natural; }
  else if (cpuAt <= WALL_LIMIT) { reason = "killed, CPU limit"; end = cpuAt; }
  else { reason = "killed, wall time"; end = WALL_LIMIT; }
  console.log(`${name}: ${reason} after ${end} s`);
}
console.log(`audit records: ${jobs.length + requests.length}`);
