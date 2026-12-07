# Control plane outage with fixed toy numbers: 300 seconds, 100 requests per second, no randomness.
SECONDS = 300
RATE = 100
OUTAGE_START = 60
OUTAGE_END = 180


def control_up(t):
    return t < OUTAGE_START or t >= OUTAGE_END


# 1. Three ways for the data plane to get its configuration.
def run(mode):
    ok = 0
    fetched_at = -1000
    for t in range(SECONDS):
        if mode == "static":
            served = True  # keeps its last known configuration
        elif mode == "perRequest":
            served = control_up(t)  # asks the control plane every time
        else:
            if t - fetched_at >= 90 and control_up(t):
                fetched_at = t  # cache with a 90 second lifetime
            served = t - fetched_at < 90
        if served:
            ok += RATE
    return ok


total = SECONDS * RATE
print(f"outage t={OUTAGE_START} to t={OUTAGE_END} of {SECONDS} s, {RATE} requests per second, {total} total")
for mode, label in (("static", "static stability"), ("cache", "cache ttl 90 s"), ("perRequest", "call per request")):
    ok = run(mode)
    print(f"{label}: {ok} ok, {total - ok} failed, success {ok / total:.3f}")

# 2. Recovery: 1000 data plane nodes fetch the configuration; the control plane serves 100 fetches per second.
NODES = 1000
CAPACITY = 100
for label, spread in (("no jitter", 1), ("jitter over 20 s", 20)):
    peak = NODES // spread
    print(f"recovery, {label}: peak {peak} fetches per second, {peak / CAPACITY:.3f} times capacity")

# 3. A bad configuration (version 3) pushed to 1000 nodes.
stages = [10, 100, 1000]
print(f"bad push, all at once: {NODES} nodes affected")
print(f"bad push, staged {', '.join(str(s) for s in stages)}: {stages[0]} nodes affected, push halts, rollback to version 2")
