# Barrier in Python. This is a single-threaded simulation, not real threads: nothing actually blocks.
# A tiny scheduler replays a fixed arrival order (by duration) and arrive() returns the released parties
# once the last one arrives. With real threads use threading.Barrier, whose wait() blocks the caller.


class Barrier:
    def __init__(self, parties, action):
        self._parties = parties
        self._action = action  # Runs once, when the last party arrives
        self._waiting = []

    def arrive(self, name):
        """Return the released parties when this one is last, otherwise an empty list (the caller waits)."""
        self._waiting.append(name)
        if len(self._waiting) < self._parties:
            print(f"{name} arrives, waits ({len(self._waiting)} of {self._parties})")
            return []
        print(f"{name} is the last party, barrier opens")
        self._action()
        released = self._waiting
        self._waiting = []  # Reset, so the same barrier works for the next phase (cyclic)
        return released


workers = [
    {"id": 1, "duration": 3, "partial": 10},
    {"id": 2, "duration": 1, "partial": 20},
    {"id": 3, "duration": 2, "partial": 30},
]
phase1_output = {}


def total():
    return sum(phase1_output.values())


barrier = Barrier(len(workers), lambda: print(f"barrier action: phase 1 total is {total()}"))

for w in sorted(workers, key=lambda w: w["duration"]):
    phase1_output[w["id"]] = w["partial"]
    print(f"worker {w['id']} finishes phase 1 (partial {w['partial']})")
    for name in barrier.arrive(f"worker {w['id']}"):
        print(f"{name} starts phase 2, reads total {total()}")
