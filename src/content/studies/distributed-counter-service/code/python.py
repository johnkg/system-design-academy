# A sharded counter, a write buffer and a HyperLogLog in Python, all on deterministic data so the output is the same every run.
# Part 1 spreads one hot key over sub-counters, part 2 buffers increments before they reach the store,
# part 3 counts unique viewers with a small HyperLogLog, part 4 sizes the shards (the same arithmetic as the estimator).

MOD, MULT = 2147483647, 16807  # a tiny deterministic random number generator (minstd), the same in every language
SHARD_CAPACITY = 35000  # increments per second one store shard handles at about 70% busy (illustrative)


class Rng:
    def __init__(self, seed):
        self.state = seed

    def next(self, n):  # an integer from 0 to n - 1
        self.state = (self.state * MULT) % MOD
        return self.state % n


# Part 1: one hot key, written 10,000 times, on 1 counter and on 8 sub-counters
def spread(increments, sub_counters):
    rng = Rng(42)
    shards = [0] * sub_counters  # each sub-counter lives on its own shard
    for _ in range(increments):
        shards[rng.next(sub_counters)] += 1
    print(f"{sub_counters} sub-counters: busiest {max(shards)}, quietest {min(shards)}, sum read from all shards {sum(shards)}")


spread(10000, 1)
spread(10000, 8)

# Part 2: 4 app servers buffer increments in memory and flush every 500
SERVERS, FLUSH_EVERY, INCREMENTS = 4, 500, 10300
buffers = [0] * SERVERS
store_writes = 0
for i in range(INCREMENTS):
    s = i % SERVERS
    buffers[s] += 1
    if buffers[s] == FLUSH_EVERY:  # one write carries 500 increments
        store_writes += 1
        buffers[s] = 0
print(f"buffered: {INCREMENTS} increments became {store_writes} store writes, {sum(buffers)} still in memory")


# Part 3: unique viewers with HyperLogLog, 1024 registers
P, M = 10, 1024
MASK32 = 0xFFFFFFFF


def hash32(text):  # FNV-1a, then the murmur3 finalizer to mix the bits
    h = 2166136261
    for ch in text.encode("ascii"):
        h = ((h ^ ch) * 16777619) & MASK32
    h ^= h >> 16
    h = (h * 0x85EBCA6B) & MASK32
    h ^= h >> 13
    h = (h * 0xC2B2AE35) & MASK32
    h ^= h >> 16
    return h


def add(registers, text):
    h = hash32(text)
    index = h >> (32 - P)  # the top 10 bits pick a register
    rest = h & ((1 << (32 - P)) - 1)  # the other 22 bits give the run of leading zeros
    rank = 1
    while rank <= 32 - P and not (rest >> (32 - P - rank)) & 1:
        rank += 1
    registers[index] = max(registers[index], rank)


def estimate(registers):
    alpha = 0.7213 / (1 + 1.079 / M)
    total = sum(2.0 ** -r for r in registers)
    return int(alpha * M * M / total + 0.5)


def merge(a, b):
    return [max(x, y) for x, y in zip(a, b)]


region_a, region_b = [0] * M, [0] * M
views = 0
for viewer in range(4000):  # region A: viewers 0 to 3999, each watches 4 times
    for _ in range(4):
        add(region_a, f"viewer-{viewer}")
        views += 1
for viewer in range(2000, 5000):  # region B: viewers 2000 to 4999, so 2000 viewers are in both
    for _ in range(4):
        add(region_b, f"viewer-{viewer}")
        views += 1
est = estimate(merge(region_a, region_b))
print(f"views counted: {views}, true unique viewers: 5000, HyperLogLog estimate: {est} ({(est - 5000) / 5000 * 100:.1f}%)")
print(f"adding the two regions' estimates gives {estimate(region_a) + estimate(region_b)}, merging the registers gives {est}")

# Part 4: shards for 1,000,000 increments a second when one post gets 20% of them
rps, hot_share = 1000000, 20
hot = rps * hot_share // 100
print(f"hot key {hot}/s needs {-(-hot // SHARD_CAPACITY)} sub-counters, all traffic needs {-(-rps // SHARD_CAPACITY)} shards")
