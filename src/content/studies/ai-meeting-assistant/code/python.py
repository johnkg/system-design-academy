# An AI meeting assistant in miniature, in Python: naming speakers, checking action item quotes, a map-reduce plan
# with its cost and missed decisions, a cost per meeting hour, and a retention sweep.
# Every number is an illustration, not a measurement. Money is in millionths of a dollar so the arithmetic stays exact.
T, P, E, F = 12000, 300, 100, 600   # transcript tokens (one hour), prompt per call, decisions and items per chunk, final output
D, W = 12, 400                      # decisions in the hour, tokens of discussion behind one decision
PRICE_IN, PRICE_OUT = 3, 15         # millionths of a dollar per token

WORDS = [(0, "we"), (400, "ship"), (900, "friday"), (2100, "agreed"), (2600, "i"), (2800, "will"), (3000, "update"),
         (3300, "the"), (3500, "plan"), (5200, "i"), (5400, "will"), (5600, "send"), (5900, "the"), (6100, "budget"),
         (6400, "by"), (6600, "monday")]
TURNS = [(0, 2000, "S1"), (2000, 5000, "S2"), (5000, 8000, "S1")]   # diarization: time ranges with anonymous labels
NAMES = {"S1": "Dana Reyes", "S2": "Lee Park"}                      # from the platform's active speaker events


def speaker_at(t):
    for start, end, label in TURNS:
        if start <= t < end:
            return NAMES.get(label, "Speaker ?")
    return "Speaker ?"


def money(micro, places):
    scale = 10 ** (6 - places)
    return f"${micro // 1000000}.{(micro % 1000000) // scale:0{places}d}"


def tenths(x):
    return f"{x // 10}.{x % 10}"


# 1. Merge words with speaker ranges into named utterances.
utterances = []
for t, word in WORDS:
    who = speaker_at(t)
    if utterances and utterances[-1][0] == who:
        utterances[-1][1].append(word)
    else:
        utterances.append([who, [word]])
for who, words in utterances:
    print(f"{who}: {' '.join(words)}")

# 2. Keep an action item only if its quote appears in the transcript. The owner is the speaker of that quote.
CANDIDATES = [("update the plan", "i will update the plan"), ("send the budget", "i will send the budget by monday"),
              ("book the venue", "i will book the venue")]
kept = 0
for task, quote in CANDIDATES:
    owner = next((who for who, words in utterances if quote in " ".join(words)), None)
    if owner:
        kept += 1
        print(f'action item: {task} | owner {owner} | quote "{quote}"')
    else:
        print(f"rejected, quote not in transcript: {task}")
print(f"{len(CANDIDATES)} candidates, {kept} kept, {len(CANDIDATES) - kept} rejected")


# 3. Map-reduce plan for the hour: calls, tokens, cost and expected missed decisions (in tenths of a decision).
def plan(chunk, overlap):
    n = -(-T // chunk)
    size = -(-T // n)
    if n == 1:
        tin, tout, calls = T + P, F, 1
    else:
        map_in = T + (n - 1) * overlap + n * P
        map_out = n * (size // 10 + E)
        tin, tout, calls = map_in + map_out + P, map_out + F, n + 1
    cost = tin * PRICE_IN + tout * PRICE_OUT
    long_chunks = D * size * 25 // 100000                   # a long chunk makes the model miss 2.5% of its decisions per 1,000 tokens
    cut = (n - 1) * max(0, W - overlap) * D * 10 // T       # decisions cut at a boundary that the overlap does not cover
    context = n - 1                                          # 0.1 decision lost per boundary to context from another chunk
    return calls, tin, tout, cost, long_chunks + cut + context


for chunk, overlap in ((1000, 200), (3000, 200), (12000, 200), (2000, 400)):
    calls, tin, tout, cost, missed = plan(chunk, overlap)
    print(f"chunks of {chunk} tokens, overlap {overlap}: {calls} calls, {tin} in, {tout} out, {money(cost, 4)}, {tenths(missed)} of {D} decisions missed")

# 4. Cost per meeting hour, with the summary cost from the plan above (chunks of 3000, overlap 200).
_, _, _, summary, _ = plan(3000, 200)
parts = [("speech to text", 600000), ("speaker labels", 150000), ("capture", 200000), ("storage and index", 30000), ("summaries", summary)]
total = sum(v for _, v in parts)
share = (summary * 1000 + total // 2) // total
print("cost per meeting hour: " + ", ".join(f"{name} {money(v, 3)}" for name, v in parts) + f", total {money(total, 3)} (summaries {tenths(share)}%)")

# 5. Retention sweep: delete meetings older than the organization's limit unless a legal hold applies.
RETENTION_DAYS = 90
MEETINGS = [(3, False), (45, False), (100, False), (200, True), (400, False)]   # (age in days, legal hold)
keep = [m for m in MEETINGS if m[0] <= RETENTION_DAYS or m[1]]
print(f"retention {RETENTION_DAYS} days, {sum(1 for m in MEETINGS if m[1])} legal hold: kept {len(keep)}, deleted {len(MEETINGS) - len(keep)}")


# 6. May capture start?
def capture_state(allowed, notice, objections):
    if not allowed:
        return "do not capture"
    if not notice:
        return "wait until the notice is shown"
    return "stop capture, apply the organization's rule" if objections else "capture"


for allowed, notice, objections in ((True, True, 0), (True, True, 1), (True, False, 0), (False, True, 0)):
    print(f"policy {'allows' if allowed else 'blocks'}, notice {'shown' if notice else 'missing'}, {objections} objections: {capture_state(allowed, notice, objections)}")
