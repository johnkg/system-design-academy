# Dependency model with toy numbers (not measurements). Failures are assumed independent unless a section says otherwise. No randomness.
MONTH_MINUTES = 43200  # 30 days


def f6(x):
    return f"{x:.6f}"


def f8(x):
    return f"{x:.8f}"


def f3(x):
    return f"{x:.3f}"


# 1. Availability bounded by hard dependencies: product of availabilities. A soft dependency has a fallback that always works.
deps = [
    ("identity", 0.9995),
    ("database", 0.9995),
    ("payments", 0.999),
    ("search", 0.995),
    ("recommendations", 0.99),
]


def availability(soft_names):
    p = 1.0
    for name, a in deps:
        if name not in soft_names:
            p *= a
    return p


for label, soft in [("all 5 hard", []), ("recommendations soft", ["recommendations"]), ("recommendations and search soft", ["recommendations", "search"])]:
    a = availability(soft)
    print(f"{label}: availability {f6(a)}, downtime {f3((1 - a) * MONTH_MINUTES)} min per month")
print(f"weakest dependency alone: {f6(min(a for _, a in deps))}")

# 2. Tier map: a service may depend only on its own tier or a lower number (tier 0 is the foundation).
tier = {"config": 0, "identity": 0, "repair": 0, "queue": 1, "database": 1, "checkout": 2, "search": 2}
base_edges = [
    ("identity", "config"), ("repair", "identity"), ("queue", "config"), ("database", "identity"),
    ("checkout", "database"), ("checkout", "queue"), ("search", "database"), ("checkout", "search"),
]


def reaches(edges, start, target):
    seen = {start}
    stack = [start]
    while stack:
        n = stack.pop()
        if n == target:
            return True
        for a, b in edges:
            if a == n and b not in seen:
                seen.add(b)
                stack.append(b)
    return False


def check(edges):
    bad = [f"{a} (tier {tier[a]}) -> {b} (tier {tier[b]})" for a, b in edges if tier[b] > tier[a]]
    cycle = any(reaches(edges, b, a) for a, b in edges)
    detail = ": " + "; ".join(bad) if bad else ""
    return f"edges {len(edges)}, violations {len(bad)}{detail}, cycle {'yes' if cycle else 'no'}"


print(f"baseline: {check(base_edges)}")
for extra in [("search", "queue"), ("database", "search"), ("identity", "database"), ("repair", "checkout")]:
    print(f"add {extra[0]} -> {extra[1]}: {check(base_edges + [extra])}")

# 3. Correlated failure: two replicas, each failing alone with probability 0.0005, plus a shared cause that takes both down.
for shared in [0, 0.0005, 0.002]:
    both = 1 - 0.0005 * 0.0005
    a = (1 - shared) * both
    print(f"shared cause {shared}: availability {f8(a)}, downtime {f3((1 - a) * MONTH_MINUTES)} min per month")
