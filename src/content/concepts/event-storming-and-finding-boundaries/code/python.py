# Event storming toy model: group domain events by the facts they touch. Invented shop, no randomness.
events = [
    ("Item Added to Cart", ["cart", "price", "catalog"]),
    ("Cart Checked Out", ["cart", "price", "catalog", "order"]),
    ("Order Placed", ["order", "customer", "price"]),
    ("Stock Reserved", ["stock", "warehouse", "order"]),
    ("Payment Captured", ["payment", "invoice", "customer"]),
    ("Invoice Issued", ["invoice", "payment", "customer"]),
    ("Order Packed", ["stock", "warehouse", "shipment", "order"]),
    ("Parcel Shipped", ["shipment", "address", "warehouse", "order"]),
    ("Parcel Delivered", ["shipment", "address", "order"]),
    ("Return Requested", ["order", "shipment", "refund"]),
    ("Refund Issued", ["refund", "payment", "invoice", "customer"]),
    ("Price Changed", ["price", "catalog"]),
]


def shared(a, b):
    return len([fact for fact in a if fact in b])


# Two events join the same boundary when they share at least `threshold` facts (single linkage).
def group(threshold):
    parent = list(range(len(events)))

    def find(i):
        if parent[i] != i:
            parent[i] = find(parent[i])
        return parent[i]

    for i in range(len(events)):
        for j in range(i + 1, len(events)):
            if shared(events[i][1], events[j][1]) >= threshold:
                parent[find(j)] = find(i)
    return [find(i) for i in range(len(events))]


for threshold in [1, 2, 3, 4]:
    roots = group(threshold)
    order = list(dict.fromkeys(roots))
    # A hand-off is a step in time order where the next event belongs to a different boundary.
    handoffs = len([i for i in range(len(events) - 1) if roots[i] != roots[i + 1]])
    print(f"threshold {threshold}: {len(order)} boundaries, {handoffs} hand-offs")
    if threshold in (2, 3):
        for n, root in enumerate(order):
            names = [events[i][0] for i in range(len(events)) if roots[i] == root]
            print(f"  B{n + 1}: {', '.join(names)}")

# The same fact can be shared by many events: count how many events touch each fact.
touches = {}
for _, facts in events:
    for fact in facts:
        touches[fact] = touches.get(fact, 0) + 1
busiest = sorted(touches.items(), key=lambda kv: (-kv[1], kv[0]))[:3]
print("facts touched by most events: " + ", ".join(f"{fact} {n}" for fact, n in busiest))
