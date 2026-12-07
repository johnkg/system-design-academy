# A build graph in Python: topological order, a cycle report, critical-path scheduling with a priority queue,
# a content-hash cache with incremental rebuilds, a shared remote cache, and a nondeterministic step.
# All names and numbers are an example, not measurements.
import heapq

# Targets: (name, seconds to build, direct dependencies, source text).
TARGETS = [
    ("base", 2, [], "v1"), ("util", 3, ["base"], "v1"), ("proto", 4, ["base"], "v1"), ("net", 5, ["util", "proto"], "v1"),
    ("db", 6, ["util"], "v1"), ("api", 4, ["net", "db"], "v1"), ("ui", 3, ["util"], "v1"), ("app", 2, ["api", "ui"], "v1"), ("tests", 5, ["app"], "v1"),
    ("docs", 5, [], "v1"), ("lint", 9, [], "v1"),
]
names = sorted(t[0] for t in TARGETS)
dur = {t[0]: t[1] for t in TARGETS}
deps = {t[0]: sorted(t[2]) for t in TARGETS}
dependents = {n: [m for m in names if n in deps[m]] for n in names}


# 1. Topological order (Kahn). Ties go to the smaller name so the order is the same on every run.
# Returns the order and the targets that could never be placed (empty when there is no cycle).
def topo_order(dep_map, all_names):
    indeg = {n: len(dep_map[n]) for n in all_names}
    heap = [(0, n) for n in all_names if indeg[n] == 0]
    heapq.heapify(heap)
    order = []
    while heap:
        _, n = heapq.heappop(heap)
        order.append(n)
        for m in all_names:
            if n in dep_map[m]:
                indeg[m] -= 1
                if indeg[m] == 0:
                    heapq.heappush(heap, (0, m))
    return order, [n for n in all_names if n not in order]


order, _ = topo_order(deps, names)
print("build order: " + " ".join(order))

# 2. Cycle detection with a useful error: Kahn leaves the targets on a cycle (and anything behind it) unplaced.
# Every one of them still depends on another unplaced target, so following those edges must repeat a name.
cyc = {"app": ["core"], "codec": ["app"], "core": ["codec", "log"], "log": []}
_, stuck = topo_order(cyc, sorted(cyc))
path = []
cur = stuck[0]
while cur not in path:
    path.append(cur)
    cur = next(d for d in cyc[cur] if d in stuck)
print("cycle: " + " -> ".join(path[path.index(cur):] + [cur]))

# 3. Scheduling on 2 workers. Priority is the longest chain of work from a target to the end of the build (its critical path),
# so the heap pops the target with the longest remaining chain first. Alphabetical order is shown for comparison.
rank = {}
for n in reversed(order):
    rank[n] = dur[n] + max([0] + [rank[m] for m in dependents[n]])


def schedule(priority, workers):
    indeg = {n: len(deps[n]) for n in names}
    ready = [(priority(n), n) for n in names if indeg[n] == 0]
    heapq.heapify(ready)
    running, log, now = [], [], 0
    while True:
        while ready and len(running) < workers:
            _, n = heapq.heappop(ready)
            running.append((now + dur[n], n))
            log.append(f"{n}@{now}")
        if not running:
            break
        now = min(r[0] for r in running)
        done = sorted(r[1] for r in running if r[0] == now)
        running = [r for r in running if r[0] != now]
        for n in done:
            for m in dependents[n]:
                indeg[m] -= 1
                if indeg[m] == 0:
                    heapq.heappush(ready, (priority(m), m))
    return now, log


span_cp, log_cp = schedule(lambda n: -rank[n], 2)
span_alpha, _ = schedule(lambda n: 0, 2)
print(f"critical path {max(rank.values())} s, total work {sum(dur.values())} s")
print(f"2 workers, longest chain first: {span_cp} s ({' '.join(log_cp)})")
print(f"2 workers, alphabetical: {span_alpha} s")


# 4. Content-hash cache. A target's cache key is a hash of its name, its source and the output hashes of its dependencies.
# Only a target whose key is new is built, so a change rebuilds exactly the targets reachable from it through dependents.
def fnv(s):  # FNV-1a, 32 bits
    h = 2166136261
    for ch in s:
        h ^= ord(ch)
        h = (h * 16777619) & 0xFFFFFFFF
    return h


source = {t[0]: t[3] for t in TARGETS}


def build(cache, src, stamp=None):  # stamp[name]: a value the step embeds in its output (a timestamp), if it does
    stamp = stamp or {}
    out, built = {}, []
    for n in order:
        key = fnv(f"{n}|{src[n]}|{','.join(str(out[d]) for d in deps[n])}")
        if key not in cache:
            built.append(n)
            cache[key] = fnv(f"{key}|{stamp.get(n, '')}")
        out[n] = cache[key]
    return built, out, cache


def reachable(changed):  # changed targets plus everything that depends on them, directly or not
    seen, stack = set(changed), list(changed)
    while stack:
        for m in dependents[stack.pop()]:
            if m not in seen:
                seen.add(m)
                stack.append(m)
    return [n for n in order if n in seen]


remote = {}
first, out_first, _ = build(remote, source)
print(f"first build: built {len(first)}, util key output {out_first['util']:08x}")
second, _, _ = build(remote, {**source, "db": "v2"})
print(f"edit db: built {' '.join(second)} (reachable from db: {' '.join(reachable(['db']))})")
third, _, _ = build(remote, source)
print(f"revert db: built {len(third)}")

# 5. A second machine with an empty local state, sharing the remote cache, builds nothing for inputs already built.
other_machine, _, _ = build(remote, source)
print(f"second machine, same inputs, shared cache: built {len(other_machine)}")


# 6. A nondeterministic step. proto embeds a build time. If its cache entry is gone, rebuilding it gives different bytes,
# so every key downstream changes too. A deterministic proto would be rebuilt alone and its dependents would still hit.
def rebuild_after_eviction(stamp_before, stamp_after):
    cache = {}
    build(cache, source, {"proto": stamp_before})
    base_out = cache[fnv("base|v1|")]
    del cache[fnv(f"proto|v1|{base_out}")]
    return build(cache, source, {"proto": stamp_after})[0]


print("proto output differs, entry evicted: built " + " ".join(rebuild_after_eviction("t1", "t2")))
print("proto output identical, entry evicted: built " + " ".join(rebuild_after_eviction("t1", "t1")))
