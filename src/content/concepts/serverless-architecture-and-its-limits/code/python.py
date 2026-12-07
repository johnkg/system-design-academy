# Serverless toy model with fixed toy prices (not any provider's real prices). No randomness.
import math

PER_MILLION = 0.2        # dollars per million invocations
PER_GB_SECOND = 0.00002  # dollars per GB-second
MEMORY_GB = 0.5
DURATION = 0.1           # seconds per invocation
MONTH_SECONDS = 2592000  # 30 days
SERVER_PRICE = 50        # dollars per month per always-on server
SERVER_RPS = 60          # usable requests per second per server
MIN_SERVERS = 2          # redundancy floor


def f3(x):
    return f"{x:.3f}"


per_request = PER_MILLION / 1000000 + MEMORY_GB * DURATION * PER_GB_SECOND


def function_cost(rps):
    return rps * MONTH_SECONDS * per_request


def servers(rps):
    return max(MIN_SERVERS, math.ceil(rps / SERVER_RPS))


# 1. Monthly cost: functions vs an always-on fleet.
for rps in [1, 10, 30, 100, 300, 1000]:
    fn = function_cost(rps)
    fleet = servers(rps) * SERVER_PRICE
    print(f"rps {rps}: functions {f3(fn)}, fleet {f3(fleet)} ({servers(rps)} servers), cheaper: {'functions' if fn < fleet else 'fleet'}")
print(f"crossover against the 2-server floor: {f3((MIN_SERVERS * SERVER_PRICE) / (MONTH_SECONDS * per_request))} rps")

# 2. Cold starts: one instance, kept warm for 600 s after its last request, Poisson arrivals.
KEEP_WARM, WARM, COLD_EXTRA = 600, 0.1, 0.8
for rps in [0.001, 0.002, 0.005, 0.008, 0.1]:
    share = math.exp(-rps * KEEP_WARM)
    p99 = WARM + COLD_EXTRA if share > 0.01 else WARM
    print(f"rps {rps}: cold share {f3(share)}, p99 {f3(p99)} s, mean {f3(WARM + COLD_EXTRA * share)} s")

# 3. Concurrency and database connections: one connection per running function vs a shared pool of 20.
DB_LIMIT, POOL = 80, 20
for rps in [100, 300, 1000, 2000]:
    running = math.ceil(rps * DURATION)
    print(f"rps {rps}: {running} running, direct {'ok' if running <= DB_LIMIT else 'refused'} ({running} of {DB_LIMIT}), pooled uses {min(running, POOL)} of {DB_LIMIT}")

# 4. At-least-once delivery: a duplicate message charges twice unless the handler is idempotent.
deliveries = [("a", 10), ("b", 20), ("b", 20), ("c", 30)]
naive = 0
safe = 0
seen = set()
for id_, amount in deliveries:
    naive += amount
    if id_ not in seen:
        seen.add(id_)
        safe += amount
print(f"deliveries {len(deliveries)}: naive total {naive}, idempotent total {safe}")
