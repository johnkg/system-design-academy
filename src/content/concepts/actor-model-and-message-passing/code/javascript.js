// A toy actor: a bounded mailbox, one message handled at a time, deterministic ticks.
// Two senders (A on odd arrivals, B on even arrivals) send to one actor.

const TICKS = 60;

function arrives(t, rate) {
  // rate messages per 10 ticks, spread evenly with integer math
  return Math.floor(((t + 1) * rate) / 10) > Math.floor((t * rate) / 10);
}

function simulate(rate, cost, capacity, mode) {
  const mailbox = []; // message ids waiting, oldest first
  const backlog = []; // sender side queue (backpressure mode only)
  let busy = 0; // ticks left on the current message
  let current = null;
  let sent = 0, dropped = 0, processed = 0, maxDepth = 0;
  const log = [];
  for (let t = 0; t < TICKS; t++) {
    if (arrives(t, rate)) {
      sent++;
      const name = sent % 2 === 1 ? "A" : "B";
      const msg = name + Math.floor((sent + 1) / 2);
      if (mode === "drop") {
        if (mailbox.length < capacity) mailbox.push(msg);
        else dropped++;
      } else {
        backlog.push(msg);
      }
    }
    if (mode === "backpressure") {
      while (backlog.length > 0 && mailbox.length < capacity) mailbox.push(backlog.shift());
    }
    maxDepth = Math.max(maxDepth, mailbox.length);
    if (busy === 0 && mailbox.length > 0) {
      current = mailbox.shift();
      busy = cost;
    }
    if (busy > 0) {
      busy--;
      if (busy === 0) {
        processed++;
        log.push(current);
      }
    }
  }
  return { sent, dropped, processed, maxDepth, depth: mailbox.length, backlog: backlog.length, log };
}

function perSenderOrderKept(log) {
  const last = { A: 0, B: 0 };
  for (const m of log) {
    const n = Number(m.slice(1));
    if (n <= last[m[0]]) return false;
    last[m[0]] = n;
  }
  return true;
}

for (const mode of ["drop", "backpressure"]) {
  const r = simulate(8, 2, 8, mode);
  console.log(`mode=${mode} sent=${r.sent} processed=${r.processed} dropped=${r.dropped}`);
  console.log(`  max mailbox depth=${r.maxDepth} final depth=${r.depth} sender backlog=${r.backlog}`);
  console.log("  first handled: " + r.log.slice(0, 6).join(" "));
  console.log("  per-sender order kept: " + (perSenderOrderKept(r.log) ? "yes" : "no"));
}

const s = simulate(4, 2, 8, "drop");
console.log(`slow sender: sent=${s.sent} processed=${s.processed} dropped=${s.dropped} max depth=${s.maxDepth}`);
