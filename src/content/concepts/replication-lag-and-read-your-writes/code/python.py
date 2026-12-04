# A primary, one lagging replica and a router, simulated in 100 ms steps with fixed numbers so that the output is the same every run.
STEPS = 900            # 90 seconds
APPLY = 10             # records the replica applies per step (100 per second)
BYTES_PER_RECORD = 200  # illustrative size of one log record
READS_PER_STEP = 10    # one read by the user who just wrote, nine by other users
MAX_LAG_MS = 1000      # lag-aware routing skips a replica that is more than this far behind


def writes_in(step):
    return 15 if 300 <= step < 400 else 8  # a 10 second burst of 150 records per second on top of 80


MODES = ("replica only", "lag aware 1000 ms", "session token")
stale = {m: 0 for m in MODES}
primary = {m: 0 for m in MODES}
lsn = 0       # position of the primary log
applied = 0   # position the replica has applied
peak_backlog = 0
peak_lag_ms = 0
behind_steps = 0
caught_up_at = 0

for step in range(STEPS):
    token = lsn  # the user's last write is the newest record
    applied = min(lsn, applied + APPLY)
    backlog = lsn - applied
    lag_ms = backlog * 100 // APPLY  # time the replica needs to clear its backlog
    if backlog > 0:
        behind_steps += 1
        caught_up_at = step + 1
    peak_backlog = max(peak_backlog, backlog)
    peak_lag_ms = max(peak_lag_ms, lag_ms)

    if applied < token:
        stale["replica only"] += 1
    if lag_ms > MAX_LAG_MS:
        primary["lag aware 1000 ms"] += 1
    elif applied < token:
        stale["lag aware 1000 ms"] += 1
    if applied < token:
        primary["session token"] += 1
    lsn += writes_in(step)

print(f"peak backlog {peak_backlog} records = {peak_backlog * BYTES_PER_RECORD} bytes, peak lag {peak_lag_ms / 1000:.1f} s")
print(f"replica behind in {behind_steps} of {STEPS} steps, caught up at {caught_up_at / 10:.1f} s")
for m in MODES:
    stale_pct = 100 * stale[m] / STEPS
    primary_pct = 100 * primary[m] / (STEPS * READS_PER_STEP)
    print(f"{m}: stale {stale[m]} of {STEPS} own-write reads ({stale_pct:.1f}%), primary serves {primary_pct:.1f}% of all reads")
