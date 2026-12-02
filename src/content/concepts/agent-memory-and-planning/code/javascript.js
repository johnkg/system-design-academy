// Memory retrieval score, reflection trigger and an illustrative retry model, on fixed numbers so that the output is the same every run.
const DECAY = 0.995; // recency decay per hour since a memory was last used
// Each memory: [what happened, hours since last used, importance 1 to 10, relevance to the current question 0 to 1].
const MEMORIES = [
  ["had breakfast", 2, 2, 0.10],
  ["asked Maria on a date", 48, 8, 0.70],
  ["argued with Tom about the project", 200, 6, 0.65],
];

const score = (hours, importance, relevance) => DECAY ** hours + importance / 10 + relevance;

const ranked = [...MEMORIES].sort((a, b) => score(b[1], b[2], b[3]) - score(a[1], a[2], a[3]));
for (const [text, hours, importance, relevance] of ranked) {
  console.log(`${text}: recency ${(DECAY ** hours).toFixed(3)}, score ${score(hours, importance, relevance).toFixed(3)}`);
}
console.log("in the prompt: " + ranked.slice(0, 2).map((m) => m[0]).join(", "));

// Reflect when the importance of recent events adds up to the threshold.
const THRESHOLD = 150;
let events = 0, total = 0;
for (const importance of Array(10).fill([8, 3, 5, 9, 2, 7]).flat()) {
  events += 1;
  total += importance;
  if (total >= THRESHOLD) break;
}
console.log(`reflection after ${events} events (importance sum ${total})`);

// Illustrative toy model, not from the Reflexion paper: a task that succeeds 50 percent of the time, retried with and without notes that are assumed to raise the chance by 15 points per failure.
for (const attempts of [1, 2, 3]) {
  const plain = 1 - 0.5 ** attempts;
  let chanceAllFail = 1.0, p = 0.5;
  for (let i = 0; i < attempts; i++) {
    chanceAllFail *= 1 - p;
    p = Math.min(1.0, p + 0.15);
  }
  console.log(`${attempts} attempts: ${plain.toFixed(3)} without notes, ${(1 - chanceAllFail).toFixed(3)} with notes`);
}
