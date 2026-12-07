// Integration styles and temporal coupling with fixed toy numbers: no randomness.

// 1. What each style couples (a rule-of-thumb rating, not a measurement).
const styles = [
  ['file transfer', 'low', 'medium', 'high'],
  ['shared database', 'medium', 'high', 'high'],
  ['sync request-response', 'high', 'medium', 'high'],
  ['async messaging', 'low', 'low', 'high'],
  ['event stream', 'low', 'low', 'medium'],
];
for (const [name, time, place, data] of styles) {
  console.log(`${name}: temporal ${time}, location ${place}, data ${data}`);
}

// 2. Availability of a 3-hop chain (independent services; the broker is assumed to be 0.999).
for (const a of [0.99, 0.999]) {
  const sync = a ** 3;
  const asyncAccept = a * 0.999;
  console.log(`service availability ${a.toFixed(3)}: sync chain ${sync.toFixed(3)}, async accept path ${asyncAccept.toFixed(3)}`);
}

// 3. The last service is down for a while. 20 requests arrive per minute, it processes 40 per minute when up.
function outage(rate, cap, start, down) {
  const end = start + down;
  const queue = []; // FIFO of [arrival minute, count]
  let delayed = 0, peak = 0, maxWait = 0, cleared = end;
  for (let m = 0; ; m++) {
    queue.push([m, rate]);
    if (m < start || m >= end) {
      let room = cap;
      while (room > 0 && queue.length > 0) {
        const take = Math.min(room, queue[0][1]);
        if (m > queue[0][0]) { delayed += take; maxWait = Math.max(maxWait, m - queue[0][0]); }
        queue[0][1] -= take;
        room -= take;
        if (queue[0][1] === 0) queue.shift();
      }
    }
    const backlog = queue.reduce((s, c) => s + c[1], 0);
    peak = Math.max(peak, backlog);
    if (m >= end && backlog === 0) { cleared = m; break; }
  }
  return { delayed, peak, maxWait, minutes: cleared - end + 1 };
}
const rate = 20, down = 10;
const r = outage(rate, 40, 10, down);
console.log(`sync: ${rate * down} requests fail during the ${down} minute outage, 0 delayed`);
console.log(`async: 0 failed, 0 lost, ${r.delayed} delayed (${rate * down} arrived during the outage), peak backlog ${r.peak}`);
console.log(`async: backlog cleared ${r.minutes} minutes after recovery, longest wait ${r.maxWait} minutes`);

// 4. Event notification vs event-carried state transfer: 60 reads, the address changes at second 20, the copy updates 5 seconds later.
const reads = 60, changeAt = 20, lag = 5;
console.log(`notification: ${reads} callbacks to the source, 0 stale reads, fails if the source is down`);
let stale = 0;
for (let t = 0; t < reads; t++) if (t >= changeAt && t < changeAt + lag) stale++;
console.log(`state transfer: 0 callbacks, ${stale} stale reads, still works if the source is down`);

// 5. Request-reply over messaging: reply delays in seconds against a 3 second timeout.
const delays = [1, 2, 5];
const got = delays.filter((d) => d <= 3).length;
console.log(`request-reply: ${got} of ${delays.length} matched by correlation id, ${delays.length - got} timed out`);
