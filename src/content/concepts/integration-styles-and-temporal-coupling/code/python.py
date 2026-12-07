# Integration styles and temporal coupling with fixed toy numbers: no randomness.

# 1. What each style couples (a rule-of-thumb rating, not a measurement).
styles = [
    ("file transfer", "low", "medium", "high"),
    ("shared database", "medium", "high", "high"),
    ("sync request-response", "high", "medium", "high"),
    ("async messaging", "low", "low", "high"),
    ("event stream", "low", "low", "medium"),
]
for name, time, place, data in styles:
    print(f"{name}: temporal {time}, location {place}, data {data}")

# 2. Availability of a 3-hop chain (independent services; the broker is assumed to be 0.999).
for a in (0.99, 0.999):
    sync = a ** 3
    async_accept = a * 0.999
    print(f"service availability {a:.3f}: sync chain {sync:.3f}, async accept path {async_accept:.3f}")


# 3. The last service is down for a while. 20 requests arrive per minute, it processes 40 per minute when up.
def outage(rate, cap, start, down):
    end = start + down
    queue = []  # FIFO of [arrival minute, count]
    delayed = peak = max_wait = 0
    cleared = end
    m = 0
    while True:
        queue.append([m, rate])
        if m < start or m >= end:
            room = cap
            while room > 0 and queue:
                take = min(room, queue[0][1])
                if m > queue[0][0]:
                    delayed += take
                    max_wait = max(max_wait, m - queue[0][0])
                queue[0][1] -= take
                room -= take
                if queue[0][1] == 0:
                    queue.pop(0)
        backlog = sum(c[1] for c in queue)
        peak = max(peak, backlog)
        if m >= end and backlog == 0:
            cleared = m
            break
        m += 1
    return delayed, peak, max_wait, cleared - end + 1


rate, down = 20, 10
delayed, peak, max_wait, minutes = outage(rate, 40, 10, down)
print(f"sync: {rate * down} requests fail during the {down} minute outage, 0 delayed")
print(f"async: 0 failed, 0 lost, {delayed} delayed ({rate * down} arrived during the outage), peak backlog {peak}")
print(f"async: backlog cleared {minutes} minutes after recovery, longest wait {max_wait} minutes")

# 4. Event notification vs event-carried state transfer: 60 reads, the address changes at second 20, the copy updates 5 seconds later.
reads, change_at, lag = 60, 20, 5
print(f"notification: {reads} callbacks to the source, 0 stale reads, fails if the source is down")
stale = sum(1 for t in range(reads) if change_at <= t < change_at + lag)
print(f"state transfer: 0 callbacks, {stale} stale reads, still works if the source is down")

# 5. Request-reply over messaging: reply delays in seconds against a 3 second timeout.
delays = [1, 2, 5]
got = sum(1 for d in delays if d <= 3)
print(f"request-reply: {got} of {len(delays)} matched by correlation id, {len(delays) - got} timed out")
