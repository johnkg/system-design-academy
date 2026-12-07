# Data ownership: services reading each other's tables, or going through the owner's API.
# Look for: how many services must change in the same release when a column changes, and how many calls one "join" costs.
# Under a stable contract the owner absorbs a storage change in its own mapping. A deliberate contract change is a separate, versioned decision.
# All numbers are toy numbers for one invented shop, not measurements.
# A reader is (service, known to the table's owner, columns it reads as "table.column").
READERS = [
    ("Billing", True, ["orders.total", "orders.status", "customers.email"]),
    ("Shipping", True, ["orders.status", "orders.customer_id", "customers.name"]),
    ("Notifications", False, ["customers.email", "customers.name", "orders.status"]),
    ("Reporting", False, ["orders.status", "orders.total", "customers.tier", "products.price"]),
    ("Checkout", True, ["products.price", "customers.tier"]),
]
CHANGES = [
    ("rename customers.email", "customers.email"),
    ("split orders.status into two columns", "orders.status"),
    ("change the type of products.price", "products.price"),
    ("move customers.tier to another table", "customers.tier"),
]


# Shared tables: every reader of the column must change in the same release.
# Owner API with a stable contract: the owner edits its own mapping and no other service changes.
def affected(column, shared):
    return [r for r in READERS if column in r[2]] if shared else []


for label, shared in [("Shared tables", True), ("Owner APIs, contract kept stable", False)]:
    print(f"== {label}")
    broken = 0
    unwarned = 0
    for i, (text, column) in enumerate(CHANGES):
        hit = affected(column, shared)
        unknown = len([r for r in hit if not r[1]])
        names = ", ".join(r[0] for r in hit) or "none"
        print(f"  C{i + 1} {text}: {len(hit)} other services must change ({names}); not known to the owner {unknown}")
        broken += len(hit)
        unwarned += unknown
    print(f"  four changes: {broken} services edited in the same release, {unwarned} of them not known to the owner")

# One page of orders with the customer name and the product title of each line.
ORDERS, LINES, MS_PER_CALL, EVENTS_PER_SECOND, LAG_SECONDS = 20, 3, 5, 5, 2
STRATEGIES = [
    ("Shared tables, one SQL join", 1, 1, 0),
    ("Owner APIs, one call per item", 1 + ORDERS + ORDERS * LINES, 1 + ORDERS + ORDERS * LINES, 0),
    ("Owner APIs, batched", 3, 2, 0),  # orders first, then customers and products together
    ("Read model filled by events", 1, 1, EVENTS_PER_SECOND * LAG_SECONDS),
]
print(f"== One page of {ORDERS} orders with {LINES} lines each, {MS_PER_CALL} ms per call")
for name, calls, rounds, stale in STRATEGIES:
    print(f"  {name}: {calls} calls, {rounds * MS_PER_CALL} ms, up to {stale} stale rows")
