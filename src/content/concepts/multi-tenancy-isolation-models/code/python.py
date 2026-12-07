# Multi-tenancy: ten tenants with skewed load under three isolation models. All numbers are toy numbers.
# Load is requests per second. Capacity is provisioned at 1.6x the load it serves (rounded up).
# Silo: one stack per tenant (minimum capacity 5). Pool: one shared stack. Bridge: the biggest tenant in a silo, the rest pooled.
# Cost = capacity + 20 per stack (toy units). Latency = 50 ms / (1 - utilisation), a queueing-style toy curve.
LOADS = [60, 10, 10, 5, 5, 4, 3, 1, 1, 1]
STACK_COST = 20
INF = float("inf")


def cap(load):
    return -(-(load * 16) // 10)


def groups_for(model):
    everyone = list(range(len(LOADS)))
    if model == "silo":
        return [([i], max(5, cap(LOADS[i]))) for i in everyone]
    if model == "pool":
        return [(everyone, cap(sum(LOADS)))]
    return [([0], cap(LOADS[0])), (everyone[1:], cap(sum(LOADS[1:])))]


def latency(load, capacity):
    u = load / capacity
    return INF if u >= 1 else 50 / (1 - u)


def fmt(ms):
    return "overloaded" if ms == INF else f"{ms:.1f} ms"


# noisy tenant offers mult times its load; with a quota it is admitted at most 1.5x its normal load
def simulate(model, noisy, mult, quota):
    groups = groups_for(model)
    admitted = []
    for i, l in enumerate(LOADS):
        offered = l * mult if i == noisy else l
        admitted.append(min(offered, l * 1.5) if quota else offered)
    rejected = LOADS[noisy] * mult - admitted[noisy]
    lat = [latency(sum(admitted[i] for i in members), c) for members, c in groups]

    def group_of(i):
        return next(k for k, (members, _) in enumerate(groups) if i in members)

    worst = max(lat[group_of(i)] for i in range(len(LOADS)) if i != noisy)
    cost = sum(c for _, c in groups) + STACK_COST * len(groups)
    return cost, len(groups), worst, lat[group_of(noisy)], rejected


# Rows per tenant in the shared tables: 10 per unit of load. A query that forgets the tenant filter returns
# every row in the database it runs against: only that tenant's rows in a silo, the whole pool otherwise.
def list_invoices(model, caller, filtered):
    rows = [l * 10 for l in LOADS]
    members = next(m for m, _ in groups_for(model) if caller in m)
    visible = [caller] if filtered else members
    returned = sum(rows[i] for i in visible)
    return returned, returned - rows[caller]


MODELS = ["silo", "pool", "bridge"]
for model in MODELS:
    cost, stacks, _, _, _ = simulate(model, 0, 1, False)
    print(f"{model}: cost {cost}, stacks {stacks}, cost per tenant {cost / len(LOADS):.1f}")
for label, noisy, mult in [("T2 x5", 1, 5), ("T1 x2", 0, 2)]:
    for quota in (False, True):
        for model in MODELS:
            _, _, worst, own, rejected = simulate(model, noisy, mult, quota)
            print(f"{label} quota {'on' if quota else 'off'} {model}: others worst {fmt(worst)}, noisy own {fmt(own)}, rejected {rejected:g}")
for model in MODELS:
    miss = list_invoices(model, 9, False)
    ok = list_invoices(model, 9, True)
    print(f"{model}: T10 without tenant filter gets {miss[0]} rows, {miss[1]} belong to others; with filter {ok[0]} rows, {ok[1]} foreign")
