# Without the pattern: each worker goes straight on to phase 2 when its own phase 1 is done.
# Real threads would make the order vary, so a single-threaded simulation replays a fixed order:
# workers finish phase 1 in order of their duration (worker 2 first, then 3, then 1).

workers = [
    {"id": 1, "duration": 3, "partial": 10},
    {"id": 2, "duration": 1, "partial": 20},
    {"id": 3, "duration": 2, "partial": 30},
]
phase1_output = {}  # Shared: worker id -> partial result

for w in sorted(workers, key=lambda w: w["duration"]):
    phase1_output[w["id"]] = w["partial"]
    print(f"worker {w['id']} finishes phase 1 (partial {w['partial']})")
    # No wait: phase 2 reads whatever is there right now
    total = sum(phase1_output.values())
    print(f"worker {w['id']} starts phase 2, reads total {total}")
print("expected total 60, so workers 2 and 3 used incomplete data")
