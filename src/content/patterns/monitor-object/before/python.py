# Without the pattern: check-then-act on shared state with no lock. Threads are simulated by a tiny scheduler
# that runs one step of the chosen thread at a time, so the unlucky interleaving is the same on every run.

counter = {"tickets": 1}  # Shared state, one ticket left


def buyer(name):
    seen = counter["tickets"]  # step 1: check
    print(f"{name} checks: {seen} left")
    yield
    if seen > 0:  # step 2: act on a value that may be stale
        counter["tickets"] -= 1
        print(f"{name} sells: {counter['tickets']} left")


threads = {"A": buyer("A"), "B": buyer("B")}
for thread_id in ["A", "B", "A", "B"]:  # A checks, B checks, A sells, B sells
    next(threads[thread_id], None)

print(f"sold 2 tickets, but only 1 existed ({counter['tickets']} left)")
