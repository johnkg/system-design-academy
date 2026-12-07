// Control plane outage with fixed toy numbers: 300 seconds, 100 requests per second, no randomness.
const SECONDS = 300;
const RATE = 100;
const OUTAGE_START = 60;
const OUTAGE_END = 180;
const controlUp = (t) => t < OUTAGE_START || t >= OUTAGE_END;

// 1. Three ways for the data plane to get its configuration.
const run = (mode) => {
  let ok = 0;
  let fetchedAt = -1000;
  for (let t = 0; t < SECONDS; t++) {
    let served;
    if (mode === "static") served = true; // keeps its last known configuration
    else if (mode === "perRequest") served = controlUp(t); // asks the control plane every time
    else {
      if (t - fetchedAt >= 90 && controlUp(t)) fetchedAt = t; // cache with a 90 second lifetime
      served = t - fetchedAt < 90;
    }
    if (served) ok += RATE;
  }
  return ok;
};
const total = SECONDS * RATE;
console.log(`outage t=${OUTAGE_START} to t=${OUTAGE_END} of ${SECONDS} s, ${RATE} requests per second, ${total} total`);
for (const [mode, label] of [["static", "static stability"], ["cache", "cache ttl 90 s"], ["perRequest", "call per request"]]) {
  const ok = run(mode);
  console.log(`${label}: ${ok} ok, ${total - ok} failed, success ${(ok / total).toFixed(3)}`);
}

// 2. Recovery: 1000 data plane nodes fetch the configuration; the control plane serves 100 fetches per second.
const NODES = 1000;
const CAPACITY = 100;
for (const [label, spread] of [["no jitter", 1], ["jitter over 20 s", 20]]) {
  const peak = NODES / spread;
  console.log(`recovery, ${label}: peak ${peak} fetches per second, ${(peak / CAPACITY).toFixed(3)} times capacity`);
}

// 3. A bad configuration (version 3) pushed to 1000 nodes.
const stages = [10, 100, 1000];
console.log(`bad push, all at once: ${NODES} nodes affected`);
console.log(`bad push, staged ${stages.join(", ")}: ${stages[0]} nodes affected, push halts, rollback to version 2`);
