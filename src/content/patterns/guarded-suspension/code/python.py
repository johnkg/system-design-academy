# Guarded Suspension in Python. The standard library has threading.Condition for real use; here a tiny
# deterministic scheduler models the interleaving: explicit ticks, and a waiting caller that is parked and
# resumed by a notify. It shows the rules of the pattern, not real thread behaviour.

PRODUCER_AT = 4  # the producer adds its job on this tick
tick = 0


def log(text: str) -> None:
    print(f"tick {tick}: {text}")


class GuardedQueue:  # guarded object
    def __init__(self) -> None:
        self._items: list[str] = []
        self._waiter: str | None = None  # the suspended caller, if any
        self.checks = 0

    def _guard(self) -> bool:  # guard condition: there is a job to take
        self.checks += 1
        return len(self._items) > 0

    def take(self, caller: str, resumed: bool = False) -> None:
        verb = "resumes, checks" if resumed else "checks"
        if not self._guard():  # the caller re-checks the guard every time it wakes, never assumes it
            log(f"{caller} {verb} guard: false, suspends")
            self._waiter = caller
            return
        log(f"{caller} {verb} guard: true, takes {self._items.pop(0)}")

    def put(self, job: str) -> None:  # changes the state first, then notifies
        self._items.append(job)
        log(f"producer adds {job}, notifies")
        caller, self._waiter = self._waiter, None
        if caller:
            self.take(caller, True)  # the woken caller runs the guard check again


queue = GuardedQueue()
wasted_polls = 0  # a suspended caller never loops, so there are no polls to waste

for tick in range(1, PRODUCER_AT + 1):
    if tick == 1:
        queue.take("consumer")
    elif tick < PRODUCER_AT:
        log("consumer is suspended (no checks)")
    else:
        queue.put("job-1")
print(f"guard checks: {queue.checks}, wasted polls: {wasted_polls}")
