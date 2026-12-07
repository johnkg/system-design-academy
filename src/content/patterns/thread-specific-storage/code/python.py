# Thread-Specific Storage in Python: threading.local gives every thread its own attributes behind one object.
# For asyncio tasks use contextvars.ContextVar instead, which follows the task, not the thread.
# The threads are real, but a turnstile (test scaffolding, not part of the pattern) forces a fixed interleaving,
# so the output is the same on every run. Reading the slot itself takes no lock.
import threading

request_id = threading.local()  # the accessor: one shared object, one slot per thread
wrong = 0


def log(request, step):  # deep helper: no id parameter, reads the current thread's slot
    global wrong
    seen = getattr(request_id, "value", None)
    if seen != request:
        wrong += 1
    print(f"request {request} {step}: log shows id {seen}{'' if seen == request else ' (WRONG)'}")


class Turnstile:  # lets each worker run its next step only when the schedule names it
    def __init__(self, order):
        self.order = order
        self.pos = 0
        self.cond = threading.Condition()

    def turn(self, name, fn):
        with self.cond:
            self.cond.wait_for(lambda: self.order[self.pos] == name)
            fn()
            self.pos += 1
            self.cond.notify_all()


turnstile = Turnstile(["A", "B", "A", "B", "A", "B"])


def worker(request):
    request_id.value = request  # fill this thread's slot
    try:
        turnstile.turn(request, lambda: log(request, "start"))
        turnstile.turn(request, lambda: log(request, "validate"))
        turnstile.turn(request, lambda: log(request, "save"))
    finally:
        del request_id.value  # clear it: a pooled thread would carry the old id into its next job


threads = [threading.Thread(target=worker, args=(name,)) for name in ("A", "B")]
for t in threads:
    t.start()
for t in threads:
    t.join()
print(f"wrong log lines: {wrong}")
print(f"main thread sees id: {getattr(request_id, 'value', None) or 'none'}")
