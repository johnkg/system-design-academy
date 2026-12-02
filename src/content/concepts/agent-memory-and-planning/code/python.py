# Memory retrieval score, reflection trigger and an illustrative retry model, on fixed numbers so that the output is the same every run.
DECAY = 0.995  # recency decay per hour since a memory was last used
# Each memory: (what happened, hours since last used, importance 1 to 10, relevance to the current question 0 to 1).
MEMORIES = [
    ("had breakfast", 2, 2, 0.10),
    ("asked Maria on a date", 48, 8, 0.70),
    ("argued with Tom about the project", 200, 6, 0.65),
]


def score(hours, importance, relevance):
    recency = DECAY ** hours
    return recency + importance / 10 + relevance


ranked = sorted(MEMORIES, key=lambda m: -score(m[1], m[2], m[3]))
for text, hours, importance, relevance in ranked:
    print(f"{text}: recency {DECAY ** hours:.3f}, score {score(hours, importance, relevance):.3f}")
print("in the prompt: " + ", ".join(m[0] for m in ranked[:2]))

# Reflect when the importance of recent events adds up to the threshold.
THRESHOLD = 150
events, total = 0, 0
for importance in [8, 3, 5, 9, 2, 7] * 10:
    events += 1
    total += importance
    if total >= THRESHOLD:
        break
print(f"reflection after {events} events (importance sum {total})")

# Illustrative toy model, not from the Reflexion paper: a task that succeeds 50 percent of the time, retried with and without notes that are assumed to raise the chance by 15 points per failure.
for attempts in (1, 2, 3):
    plain = 1 - 0.5 ** attempts
    chance_all_fail, p = 1.0, 0.5
    for _ in range(attempts):
        chance_all_fail *= 1 - p
        p = min(1.0, p + 0.15)
    print(f"{attempts} attempts: {plain:.3f} without notes, {1 - chance_all_fail:.3f} with notes")
