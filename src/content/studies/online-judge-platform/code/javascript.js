// A verdict from limits and test cases, contest standings that survive a rejudge, a burst queue at contest end,
// fair queue order and a toy similarity check, in JavaScript.
// All numbers are an example, not measurements.
const CPU_LIMIT_MS = 1000, MEM_LIMIT_MB = 256, WALL_FACTOR = 3; // the wall clock limit catches sleepers that use no CPU

// One test run is [cpu ms, wall ms, memory MB, exit code, program output, expected output].
const BASE = [
  [120, 130, 40, 0, "42\n", "42"],
  [300, 320, 40, 0, "7", "7"],
  [450, 460, 64, 0, "100 \n", "100"],
  [900, 910, 128, 0, "x", "x"],
];

function judge(tests) {
  // Run the tests in order and stop at the first one that fails.
  for (let i = 0; i < tests.length; i++) {
    const [cpu, wall, mem, code, got, want] = tests[i];
    if (mem > MEM_LIMIT_MB) return ["Memory limit exceeded", i + 1];
    if (cpu > CPU_LIMIT_MS || wall > CPU_LIMIT_MS * WALL_FACTOR) return ["Time limit exceeded", i + 1];
    if (code !== 0) return ["Runtime error", i + 1];
    if (got.trim() !== want.trim()) return ["Wrong answer", i + 1];
  }
  return ["Accepted", tests.length];
}

function variant(index, run) {
  const tests = [...BASE];
  tests[index] = run;
  return tests;
}

const submissions = [
  ["correct", BASE],
  ["off by one", variant(2, [450, 460, 64, 0, "41", "42"])],
  ["slow loop", variant(1, [1400, 1420, 40, 0, "7", "7"])],
  ["sleeper", variant(0, [10, 3500, 40, 0, "42", "42"])],
  ["memory hog", variant(3, [900, 910, 300, 0, "x", "x"])],
  ["crash", variant(0, [5, 6, 10, 139, "", "42"])],
];
let ranTotal = 0;
for (const [name, tests] of submissions) {
  const [verdict, ran] = judge(tests);
  ranTotal += ran;
  const detail = verdict === "Accepted" ? `${ran} of ${tests.length} tests` : `on test ${ran}`;
  console.log(`${name}: ${verdict} (${detail})`);
}
console.log(`tests run: ${ranTotal} of ${submissions.length * BASE.length}`);

// Standings: rank by problems solved, then by penalty. Penalty is the minute of each accepted problem plus 20 minutes
// for every wrong attempt before it. Compile errors and attempts after an accept do not count.
// The last field says the verdict came from a faulty test, so a rejudge can fix it.
const LOG = [
  [5, "bo", "A", "CE", false],
  [10, "ana", "A", "AC", false],
  [25, "bo", "A", "WA", false],
  [30, "cy", "B", "WA", true],
  [31, "bo", "A", "AC", false],
  [40, "ana", "B", "WA", true],
  [55, "ana", "B", "AC", false],
];

function standings(log) {
  const solved = { ana: 0, bo: 0, cy: 0 };
  const penalty = { ana: 0, bo: 0, cy: 0 };
  const wrong = {};
  const done = new Set();
  for (const [minute, user, prob, verdict] of log) {
    const key = user + "/" + prob;
    if (done.has(key)) continue;
    if (verdict === "AC") {
      done.add(key);
      solved[user] += 1;
      penalty[user] += minute + 20 * (wrong[key] || 0);
    } else if (verdict !== "CE") {
      wrong[key] = (wrong[key] || 0) + 1;
    }
  }
  const order = Object.keys(solved).sort((a, b) => solved[b] - solved[a] || penalty[a] - penalty[b] || (a < b ? -1 : 1));
  return order.map((u, i) => `${i + 1}. ${u}: ${solved[u]} solved, penalty ${penalty[u]}`);
}

console.log("standings before the rejudge");
for (const line of standings(LOG)) console.log(line);
const rejudged = LOG.map(([m, u, p, v, bad]) => [m, u, p, bad ? "AC" : v, bad]);
console.log("standings after the rejudge");
for (const line of standings(rejudged)) console.log(line);

// Contest end burst. 90 percent of the users submit about once every 2 minutes, 10 percent retry up to 6 times a minute.
// Rates are kept as twice the per minute rate, so that every number is a whole number.
function burst(users, cap, workers, judgeSeconds, seconds) {
  const normal = Math.floor((users * 9) / 10), heavy = Math.floor(users / 10);
  const arrivals = Math.floor((normal * Math.min(1, 2 * cap) + heavy * Math.min(12, 2 * cap)) / 120);
  const capacity = Math.floor(workers / judgeSeconds);
  const queue = Math.max(0, arrivals - capacity) * seconds;
  return [arrivals, capacity, queue, Math.floor(queue / capacity)];
}

for (const [cap, workers] of [[6, 300], [2, 300], [1, 300], [6, 640]]) {
  const [arrivals, capacity, queue, wait] = burst(6000, cap, workers, 6, 300);
  console.log(`cap ${cap}/min, ${workers} workers: ${arrivals}/s arrive, ${capacity}/s judged, queue ${queue}, last wait ${wait} s`);
}
const need = 105 * 6;
console.log(`Little: 105/s x 6 s = ${need} workers, with 30 percent headroom ${Math.floor((need * 130) / 100)}`);

// Fair order: take one submission per user per round, so one flooder cannot push the others to the back. Assume they arrived as ana's 3, then bo's 2, then cy's 1.
const queued = { ana: 3, bo: 2, cy: 1 };
const names = Object.keys(queued).sort();
const fair = [], fifo = [];
for (let r = 1; r <= 3; r++) for (const u of names) if (r <= queued[u]) fair.push(u + r);
for (const u of names) for (let r = 1; r <= queued[u]; r++) fifo.push(u + r);
console.log("fair order: " + fair.join(" "));
console.log(`cy1 is served at position ${fair.indexOf("cy1") + 1}, first come first served would be ${fifo.indexOf("cy1") + 1}`);

// Toy similarity: share of distinct words that two solutions have in common. Real checkers normalise names first.
function similarity(a, b) {
  const x = new Set(a.split(" ")), y = new Set(b.split(" "));
  const common = [...x].filter((w) => y.has(w)).length;
  return Math.floor((common * 100) / new Set([...x, ...y]).size);
}

const s1 = "read n sum loop print total";
const s2 = "read n loop sum print total";
const s3 = "read n sort print first";
console.log(`similarity s1/s2 ${similarity(s1, s2)}%, s1/s3 ${similarity(s1, s3)}%`);
