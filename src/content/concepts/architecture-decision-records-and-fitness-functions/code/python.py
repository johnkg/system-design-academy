# Architecture fitness function: a dependency graph with layer rules, checked on every change.
# Look for: which added edges each rule rejects, and how violations pile up over 12 weeks with and without the check.
# Modules sit in rings. A module may depend on its own ring or a lower one (rule "layer"), and no edge may sit on a cycle (rule "cycle").
# The numbers are toy values chosen to show the mechanics, not measurements.
RING = {"orders_api": 3, "admin_ui": 3, "sql_store": 3, "mail_client": 3, "checkout": 2, "reporting": 2, "order": 1, "pricing": 1}
BASE = [
    ("orders_api", "checkout"), ("admin_ui", "reporting"), ("checkout", "order"), ("checkout", "pricing"),
    ("reporting", "order"), ("pricing", "order"), ("sql_store", "order"), ("mail_client", "order"),
]
# One proposed change per week: a new dependency from -> to.
WEEKLY = [
    ("orders_api", "order"), ("pricing", "sql_store"), ("admin_ui", "checkout"), ("checkout", "orders_api"),
    ("reporting", "pricing"), ("order", "pricing"), ("mail_client", "pricing"), ("order", "mail_client"),
    ("sql_store", "pricing"), ("reporting", "sql_store"), ("checkout", "reporting"), ("pricing", "checkout"),
]
MODES = [("no check", []), ("layer rule", ["layer"]), ("layer + cycle rules", ["layer", "cycle"])]


def reaches(edges, start, target):
    seen = {start}
    todo = [start]
    while todo:
        n = todo.pop()
        if n == target:
            return True
        for a, b in edges:
            if a == n and b not in seen:
                seen.add(b)
                todo.append(b)
    return False


def broken(edges, edge):
    """The rules an edge breaks, judged against all edges present."""
    a, b = edge
    r = []
    if RING[b] > RING[a]:
        r.append("layer")
    if reaches(edges, b, a):
        r.append("cycle")
    return r


def violations(edges):
    return sum(1 for e in edges if broken(edges, e))


print(f"baseline: {len(BASE)} edges, {violations(BASE)} violations")
for e in [("pricing", "sql_store"), ("order", "pricing"), ("checkout", "orders_api"), ("orders_api", "order")]:
    with_it = BASE + [e]
    print(f"add {e[0]} -> {e[1]}: breaks [{', '.join(broken(with_it, e)) or 'nothing'}], graph violations {violations(with_it)}")

for name, rules in MODES:
    edges = list(BASE)
    blocked = 0
    series = []
    for e in WEEKLY:
        trial = edges + [e]
        if any(r in rules for r in broken(trial, e)):
            blocked += 1  # the check fails the change, so the edge never merges
        else:
            edges = trial
        series.append(violations(edges))
    print(f"{name}: violations by week {' '.join(map(str, series))}; blocked {blocked}; edges {len(edges)}")
