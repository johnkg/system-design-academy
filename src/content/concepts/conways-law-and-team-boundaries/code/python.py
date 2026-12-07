# Conway's law toy model: cross-team hand-offs for three features under two team layouts,
# and communication paths n(n-1)/2. Toy numbers, no randomness.
features = [
    ("promo code", [("cart-ui", "cart-svc"), ("cart-svc", "cart-data")]),
    ("regional prices", [("cat-ui", "cat-svc"), ("cat-svc", "cat-data"), ("cat-svc", "cart-svc")]),
    ("card checkout", [("cart-ui", "cart-svc"), ("cart-svc", "pay-svc"), ("pay-svc", "pay-data")]),
]


def by_layer(c):
    if c.endswith("-ui"):
        return "ui team"
    return "service team" if c.endswith("-svc") else "data team"


def by_domain(c):
    return c.split("-")[0] + " team"


layouts = [("layer", by_layer), ("domain", by_domain)]

for layout, owner in layouts:
    total = 0
    for name, edges in features:
        handoffs = sum(1 for a, b in edges if owner(a) != owner(b))
        teams = len({owner(c) for edge in edges for c in edge})
        total += handoffs
        print(f"layout {layout}: {name}: {handoffs} hand-offs, {teams} teams")
    print(f"layout {layout}: total {total} hand-offs")


def paths(n):
    return n * (n - 1) // 2


for n in [5, 8, 12, 20, 60]:
    print(f"people {n}: {paths(n)} paths")

# Split 20 people into t equal teams: paths inside each team plus one path per pair of teams.
for t in [1, 2, 4]:
    size = 20 // t
    print(f"20 people in {t} teams of {size}: {t * paths(size)} inside, {paths(t)} between, {t * paths(size) + paths(t)} total")
