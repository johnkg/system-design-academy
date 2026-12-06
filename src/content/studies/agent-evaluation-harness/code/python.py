# Reliability scores from repeated trials, grader order, a cost budget and a release gate, in Python.
# All numbers are an example, not measurements.
from math import comb

TRIALS = 5
# Successes out of 5 trials for each task in a small example suite.
RESULTS = {"fix-null-bug": 5, "add-endpoint": 4, "rename-api": 5, "parse-logs": 2,
           "migrate-db": 0, "write-tests": 5, "refund-flow": 4, "cleanup-cache": 5}


def pass_hat(c, n, k):
    # Chance that k trials drawn from the n that were run are all successes: C(c, k) / C(n, k).
    return comb(c, k) / comb(n, k)


def pass_at(c, n, k):
    # Chance that at least one of k trials succeeds.
    return 1 - comb(n - c, k) / comb(n, k)


for k in (1, 3, 5):
    hat = sum(pass_hat(c, TRIALS, k) for c in RESULTS.values()) / len(RESULTS)
    at = sum(pass_at(c, TRIALS, k) for c in RESULTS.values()) / len(RESULTS)
    print(f"k={k}: pass^k {hat:.3f}, pass@k {at:.3f}")

# Flaky or broken: a task that always fails is a broken task or a clear agent gap, a mixed one needs a look.
stable_pass = sum(1 for c in RESULTS.values() if c == TRIALS)
stable_fail = sum(1 for c in RESULTS.values() if c == 0)
mixed = len(RESULTS) - stable_pass - stable_fail
print(f"stable pass {stable_pass}, stable fail {stable_fail}, mixed {mixed}")

# Graders: the cheap programmatic check runs first, the judge only sees runs that passed it.
JUDGE_CENTS = 3
PASS_SCORE = 4  # judge score out of 5
runs = [("a", True, 5), ("b", True, 3), ("c", False, 0), ("d", True, 4), ("e", False, 0), ("f", True, 5)]
judged = [r for r in runs if r[1]]
passed = [r for r in judged if r[2] >= PASS_SCORE]
print(f"{len(runs)} runs, {len(judged)} judged, {len(passed)} passed, judge cost {len(judged) * JUDGE_CENTS} cents instead of {len(runs) * JUDGE_CENTS}")

# Budget: stop starting runs once the next one would go over the budget.
RUN_CENTS, BUDGET_CENTS, PLANNED = 24, 1000, 50
started = min(PLANNED, BUDGET_CENTS // RUN_CENTS)
print(f"budget {BUDGET_CENTS} cents: {started} of {PLANNED} runs started, {PLANNED - started} not run, spent {started * RUN_CENTS} cents")

# Release gate: block when the candidate passes fewer runs than the baseline minus a margin.
BASELINE_PASSES, CANDIDATE_PASSES, MARGIN, TOTAL = 480, 462, 12, 600
verdict = "block" if CANDIDATE_PASSES < BASELINE_PASSES - MARGIN else "allow"
print(f"baseline {BASELINE_PASSES}/{TOTAL}, candidate {CANDIDATE_PASSES}/{TOTAL}, margin {MARGIN}: {verdict}")
