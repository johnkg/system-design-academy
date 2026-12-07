// Without the pattern: the consumer polls the queue in a loop. A tiny deterministic scheduler replaces real
// threads (explicit ticks, consumer first, then producer) so the output is the same on every run.

const PRODUCER_AT = 4; // the producer adds its job on this tick
const queue = [];
let polls = 0;
let wasted = 0;

for (let tick = 1; ; tick++) {
  // consumer's turn: check the queue, and check again next tick if it was empty
  polls += 1;
  if (queue.length === 0) {
    wasted += 1;
    console.log(`tick ${tick}: consumer polls queue: empty (wasted poll ${wasted})`);
  } else {
    console.log(`tick ${tick}: consumer polls queue: takes ${queue.shift()}`);
    break;
  }
  // producer's turn
  if (tick === PRODUCER_AT) {
    queue.push("job-1");
    console.log(`tick ${tick}: producer adds job-1`);
  }
}
console.log(`polls: ${polls}, wasted polls: ${wasted}`);
