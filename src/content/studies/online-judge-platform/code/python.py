# A verdict from limits and test cases, contest standings that survive a rejudge, a burst queue at contest end,
# fair queue order and a toy similarity check, in Python.
# All numbers are an example, not measurements.
CPU_LIMIT_MS, MEM_LIMIT_MB, WALL_FACTOR = 1000, 256, 3  # the wall clock limit catches sleepers that use no CPU

# One test run is (cpu ms, wall ms, memory MB, exit code, program output, expected output).
BASE = [
    (120, 130, 40, 0, "42\n", "42"),
    (300, 320, 40, 0, "7", "7"),
    (450, 460, 64, 0, "100 \n", "100"),
    (900, 910, 128, 0, "x", "x"),
]


def judge(tests):
    # Run the tests in order and stop at the first one that fails.
    for i, (cpu, wall, mem, code, got, want) in enumerate(tests, 1):
        if mem > MEM_LIMIT_MB:
            return "Memory limit exceeded", i
        if cpu > CPU_LIMIT_MS or wall > CPU_LIMIT_MS * WALL_FACTOR:
            return "Time limit exceeded", i
        if code != 0:
            return "Runtime error", i
        if got.strip() != want.strip():
            return "Wrong answer", i
    return "Accepted", len(tests)


def variant(index, run):
    tests = list(BASE)
    tests[index] = run
    return tests


submissions = [
    ("correct", BASE),
    ("off by one", variant(2, (450, 460, 64, 0, "41", "42"))),
    ("slow loop", variant(1, (1400, 1420, 40, 0, "7", "7"))),
    ("sleeper", variant(0, (10, 3500, 40, 0, "42", "42"))),
    ("memory hog", variant(3, (900, 910, 300, 0, "x", "x"))),
    ("crash", variant(0, (5, 6, 10, 139, "", "42"))),
]
ran_total = 0
for name, tests in submissions:
    verdict, ran = judge(tests)
    ran_total += ran
    detail = f"{ran} of {len(tests)} tests" if verdict == "Accepted" else f"on test {ran}"
    print(f"{name}: {verdict} ({detail})")
print(f"tests run: {ran_total} of {len(submissions) * len(BASE)}")

# Standings: rank by problems solved, then by penalty. Penalty is the minute of each accepted problem plus 20 minutes
# for every wrong attempt before it. Compile errors and attempts after an accept do not count.
# The last field says the verdict came from a faulty test, so a rejudge can fix it.
LOG = [
    (5, "bo", "A", "CE", False),
    (10, "ana", "A", "AC", False),
    (25, "bo", "A", "WA", False),
    (30, "cy", "B", "WA", True),
    (31, "bo", "A", "AC", False),
    (40, "ana", "B", "WA", True),
    (55, "ana", "B", "AC", False),
]


def standings(log):
    solved = {"ana": 0, "bo": 0, "cy": 0}
    penalty = {"ana": 0, "bo": 0, "cy": 0}
    wrong, done = {}, set()
    for minute, user, prob, verdict, _ in log:
        key = (user, prob)
        if key in done:
            continue
        if verdict == "AC":
            done.add(key)
            solved[user] += 1
            penalty[user] += minute + 20 * wrong.get(key, 0)
        elif verdict != "CE":
            wrong[key] = wrong.get(key, 0) + 1
    order = sorted(solved, key=lambda u: (-solved[u], penalty[u], u))
    return [f"{rank}. {u}: {solved[u]} solved, penalty {penalty[u]}" for rank, u in enumerate(order, 1)]


print("standings before the rejudge")
for line in standings(LOG):
    print(line)
rejudged = [(m, u, p, "AC" if bad else v, bad) for m, u, p, v, bad in LOG]
print("standings after the rejudge")
for line in standings(rejudged):
    print(line)


# Contest end burst. 90 percent of the users submit about once every 2 minutes, 10 percent retry up to 6 times a minute.
# Rates are kept as twice the per minute rate, so that every number is a whole number.
def burst(users, cap, workers, judge_s, seconds):
    normal, heavy = users * 9 // 10, users // 10
    arrivals = (normal * min(1, 2 * cap) + heavy * min(12, 2 * cap)) // 120
    capacity = workers // judge_s
    queue = max(0, arrivals - capacity) * seconds
    return arrivals, capacity, queue, queue // capacity


for cap, workers in [(6, 300), (2, 300), (1, 300), (6, 640)]:
    arrivals, capacity, queue, wait = burst(6000, cap, workers, 6, 300)
    print(f"cap {cap}/min, {workers} workers: {arrivals}/s arrive, {capacity}/s judged, queue {queue}, last wait {wait} s")
need = 105 * 6
print(f"Little: 105/s x 6 s = {need} workers, with 30 percent headroom {need * 130 // 100}")

# Fair order: take one submission per user per round, so one flooder cannot push the others to the back. Assume they arrived as ana's 3, then bo's 2, then cy's 1.
queued = {"ana": 3, "bo": 2, "cy": 1}
fair = [f"{u}{r}" for r in range(1, 4) for u in sorted(queued) if r <= queued[u]]
fifo = [f"{u}{r}" for u in sorted(queued) for r in range(1, queued[u] + 1)]
print("fair order: " + " ".join(fair))
print(f"cy1 is served at position {fair.index('cy1') + 1}, first come first served would be {fifo.index('cy1') + 1}")


# Toy similarity: share of distinct words that two solutions have in common. Real checkers normalise names first.
def similarity(a, b):
    x, y = set(a.split()), set(b.split())
    return len(x & y) * 100 // len(x | y)


s1 = "read n sum loop print total"
s2 = "read n loop sum print total"
s3 = "read n sort print first"
print(f"similarity s1/s2 {similarity(s1, s2)}%, s1/s3 {similarity(s1, s3)}%")
