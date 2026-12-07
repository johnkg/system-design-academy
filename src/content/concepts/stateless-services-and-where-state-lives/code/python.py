# Sticky vs stateless routing: toy model with made-up numbers. No randomness.
# 4 instances, 16 users. Sticky: a user is pinned to one instance that holds the session in memory.
# Stateless: the session lives in a shared store and each request goes to the next instance in turn.
INSTANCES, USERS, HEAVY_WEIGHT, IN_FLIGHT = 4, 16, 10, 2
APP_MS, STORE_HOP_MS = 5, 1


def f3(x):
    return f"{x:.3f}"


def home(u):
    return (u * 3 + (u // 3) * 2) % INSTANCES  # the pinned instance of user u


# Run one scenario. event: none | crash0 | scalein | scalein-drain | storedown. heavy = number of heavy users (ids 0..heavy-1).
def run(mode, event, heavy):
    def weight(u):
        return HEAVY_WEIGHT if u < heavy else 1

    total = sum(weight(u) for u in range(USERS))
    if event == "crash0":
        removed = 0
    elif event.startswith("scalein"):
        removed = INSTANCES - 1
    else:
        removed = -1
    live = [i for i in range(INSTANCES) if i != removed]
    load = [0.0] * INSTANCES
    lost = 0
    for u in range(USERS):
        target = home(u)
        if target == removed:
            if mode == "sticky":
                lost += 1  # the session lived only in that instance's memory
            while target not in live:
                target = (target + 1) % INSTANCES  # next live instance
        if mode == "sticky":
            load[target] += weight(u)
    if mode == "stateless":
        for i in live:
            load[i] = total / len(live)
    shown = [load[i] for i in live]
    mean = total / len(live)
    shutdown_fail = IN_FLIGHT if event in ("crash0", "scalein") else 0
    outage_fail = total if event == "storedown" and mode == "stateless" else 0
    ms = APP_MS + (STORE_HOP_MS if mode == "stateless" else 0)
    print(f"{mode} {event} heavy {heavy}: live {len(live)}, sessions lost {lost}, requests failed {shutdown_fail + outage_fail}, load [{', '.join(f3(x) for x in shown)}], skew {f3(max(shown) / mean)}, latency {ms} ms")


for mode in ["sticky", "stateless"]:
    for heavy in [0, 4]:
        run(mode, "none", heavy)
    for event in ["crash0", "scalein", "scalein-drain", "storedown"]:
        run(mode, event, 4)
