// Without the pattern: each worker goes straight on to phase 2 when its own phase 1 is done.
// Real threads would make the order vary, so a single-threaded simulation replays a fixed order:
// workers finish phase 1 in order of their duration (worker 2 first, then 3, then 1).

const workers = [
  { id: 1, duration: 3, partial: 10 },
  { id: 2, duration: 1, partial: 20 },
  { id: 3, duration: 2, partial: 30 },
];
const phase1Output = {}; // Shared: worker id -> partial result

const finishOrder = [...workers].sort((a, b) => a.duration - b.duration);
for (const w of finishOrder) {
  phase1Output[w.id] = w.partial;
  console.log(`worker ${w.id} finishes phase 1 (partial ${w.partial})`);
  // No wait: phase 2 reads whatever is there right now
  const total = Object.values(phase1Output).reduce((a, b) => a + b, 0);
  console.log(`worker ${w.id} starts phase 2, reads total ${total}`);
}
console.log("expected total 60, so workers 2 and 3 used incomplete data");
