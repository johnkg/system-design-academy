# A warm pool absorbing a burst, peak capacity from Little's law, an egress allow list with a credential broker,
# and a watchdog that kills runaway jobs, in Python.
# All numbers are an example, not measurements.
COLD_MS, WARM_MS = 1500, 150  # start time from a cold boot, and from a ready sandbox in the pool
IDLE_CENTS_PER_DAY = 47       # cost of keeping one 1 GB sandbox ready for a day


def burst(pool, arrivals, refill, seconds):
    # Each second: arrivals take ready sandboxes, the rest are cold starts, then the pool refills up to its size.
    idle, warm, cold = pool, 0, 0
    for _ in range(seconds):
        hit = min(idle, arrivals)
        warm += hit
        cold += arrivals - hit
        idle = min(pool, idle - hit + refill)
    return warm, cold


def report(pool, refill):
    warm, cold = burst(pool, 70, refill, 10)
    total = warm + cold
    share = (cold * 100 + total // 2) // total
    avg = (warm * WARM_MS + cold * COLD_MS + total // 2) // total
    print(f"pool {pool}, refill {refill}/s: {cold} cold of {total} starts ({share}%), average start {avg} ms, idle cost {(pool * IDLE_CENTS_PER_DAY + 50) // 100} dollars a day")


report(100, 40)
report(200, 40)
report(340, 40)
report(100, 70)

# Little's law: busy sandboxes = starts per second x seconds per job, plus headroom.
peak_starts, seconds_each, headroom_percent = 70, 8, 25
busy = peak_starts * seconds_each
print(f"{peak_starts} starts/s x {seconds_each} s = {busy} busy sandboxes, capacity target {busy * (100 + headroom_percent) // 100}")

# Egress: allow list per tenant. The value is the credential the broker adds, or "" for none.
ALLOW = {"pypi.org": "", "api.example.com": "example-api-token"}
SANDBOX_ENV = ["PATH", "LANG", "HOME"]
secrets_inside = sum(1 for name in SANDBOX_ENV if "TOKEN" in name or "KEY" in name)
requests = ["pypi.org", "api.example.com", "evil.example.net", "203.0.113.9"]
for host in requests:
    if host in ALLOW:
        note = f"credential {ALLOW[host]} added by the broker" if ALLOW[host] else "no credential needed"
        print(f"{host}: allowed, {note}")
    else:
        print(f"{host}: blocked")
print(f"secrets inside the sandbox: {secrets_inside}")

# Watchdog: limits are 10 CPU seconds (100 tenths) and 30 seconds of wall time. Rates are tenths of a CPU.
CPU_LIMIT_TENTHS, WALL_LIMIT = 100, 30
jobs = [("tight loop", 20, 60), ("slow burn", 9, 60), ("sleeper", 0, 45), ("short task", 5, 8)]
for name, rate, natural in jobs:
    cpu_at = (CPU_LIMIT_TENTHS + rate - 1) // rate if rate > 0 else 1000000
    if natural <= cpu_at and natural <= WALL_LIMIT:
        reason, end = "finished", natural
    elif cpu_at <= WALL_LIMIT:
        reason, end = "killed, CPU limit", cpu_at
    else:
        reason, end = "killed, wall time", WALL_LIMIT
    print(f"{name}: {reason} after {end} s")
print(f"audit records: {len(jobs) + len(requests)}")
