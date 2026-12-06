// Reliability scores from repeated trials, grader order, a cost budget and a release gate, in JavaScript.
// All numbers are an example, not measurements.
const TRIALS = 5;
// Successes out of 5 trials for each task in a small example suite.
const RESULTS = { 'fix-null-bug': 5, 'add-endpoint': 4, 'rename-api': 5, 'parse-logs': 1,
  'migrate-db': 0, 'write-tests': 5, 'refund-flow': 4, 'cleanup-cache': 5 };
const counts = Object.values(RESULTS);

function comb(n, k) {
  if (k > n) return 0;
  let r = 1;
  for (let i = 1; i <= k; i++) r = (r * (n - k + i)) / i;
  return Math.round(r);
}

// Chance that k trials drawn from the n that were run are all successes: C(c, k) / C(n, k).
const passHat = (c, n, k) => comb(c, k) / comb(n, k);
// Chance that at least one of k trials succeeds.
const passAt = (c, n, k) => 1 - comb(n - c, k) / comb(n, k);
const mean = (f) => counts.reduce((s, c) => s + f(c), 0) / counts.length;

for (const k of [1, 3, 5]) {
  console.log(`k=${k}: pass^k ${mean((c) => passHat(c, TRIALS, k)).toFixed(3)}, pass@k ${mean((c) => passAt(c, TRIALS, k)).toFixed(3)}`);
}

// Flaky or broken: a task that always fails is a broken task or a clear agent gap, a mixed one needs a look.
const stablePass = counts.filter((c) => c === TRIALS).length;
const stableFail = counts.filter((c) => c === 0).length;
const mixed = counts.length - stablePass - stableFail;
console.log(`stable pass ${stablePass}, stable fail ${stableFail}, mixed ${mixed}`);

// Graders: the cheap programmatic check runs first, the judge only sees runs that passed it.
const JUDGE_CENTS = 3;
const PASS_SCORE = 4; // judge score out of 5
const runs = [['a', true, 5], ['b', true, 3], ['c', false, 0], ['d', true, 4], ['e', false, 0], ['f', true, 5]];
const judged = runs.filter((r) => r[1]);
const passed = judged.filter((r) => r[2] >= PASS_SCORE);
console.log(`${runs.length} runs, ${judged.length} judged, ${passed.length} passed, judge cost ${judged.length * JUDGE_CENTS} cents instead of ${runs.length * JUDGE_CENTS}`);

// Budget: stop starting runs once the next one would go over the budget.
const RUN_CENTS = 24, BUDGET_CENTS = 1000, PLANNED = 50;
const started = Math.min(PLANNED, Math.floor(BUDGET_CENTS / RUN_CENTS));
console.log(`budget ${BUDGET_CENTS} cents: ${started} of ${PLANNED} runs started, ${PLANNED - started} not run, spent ${started * RUN_CENTS} cents`);

// Release gate: block when the candidate passes fewer runs than the baseline minus a margin.
const BASELINE_PASSES = 480, CANDIDATE_PASSES = 462, MARGIN = 12, TOTAL = 600;
const verdict = CANDIDATE_PASSES < BASELINE_PASSES - MARGIN ? 'block' : 'allow';
console.log(`baseline ${BASELINE_PASSES}/${TOTAL}, candidate ${CANDIDATE_PASSES}/${TOTAL}, margin ${MARGIN}: ${verdict}`);
