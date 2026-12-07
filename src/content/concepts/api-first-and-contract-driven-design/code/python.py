# API contract toy model: fixed toy data, no randomness.
CONSUMERS = [
    ("web", ["id", "name", "status", "total", "currency"]),
    ("mobile", ["id", "name", "status", "total"]),
    ("billing", ["id", "total", "currency", "created"]),
    ("reports", ["id", "status", "total", "created", "notes"]),
    ("partner", ["id", "email", "status", "total"]),
]
K = len(CONSUMERS)

# 1. Classify proposed changes and count the consumers each would break.
# kind: add is non-breaking; remove, rename, tighten and meaning are breaking.
# A schema diff flags remove, rename and tighten; a changed meaning keeps the same shape, so it is not flagged.
CHANGES = [
    ("A", "add optional field discount", "add", "discount"),
    ("B", "remove field notes", "remove", "notes"),
    ("C", "rename total to amount", "rename", "total"),
    ("D", "tighten request field currency to 3 letters", "tighten", "currency"),
    ("E", "total changes from cents to dollars", "meaning", "total"),
    ("F", "add endpoint /orders/export", "add", "export"),
]
breaking_count = 0
broken_total = 0
for cid, text, kind, field in CHANGES:
    breaking = kind != "add"
    broken = sum(1 for _, used in CONSUMERS if field in used) if breaking else 0
    flagged = kind in ("remove", "rename", "tighten")
    if breaking:
        breaking_count += 1
    broken_total += broken
    print(f"change {cid} {text}: {'breaking' if breaking else 'additive'}, breaks {broken} of {K}, schema diff flags: {'yes' if flagged else 'no'}")
print(f"breaking changes: {breaking_count} of {len(CHANGES)}, consumer breaks in total: {broken_total}")

# 2. Finish time in days. Without a contract the clients wait for the backend.
# With a contract and a mock the three teams work at once; each late contract change costs 1 day at the end.
BACKEND, FRONTEND, MOBILE = 8, 6, 5
sequential = BACKEND + max(FRONTEND, MOBILE)
print(f"sequential: {sequential} days")
for design in [1, 2, 4]:
    for late in [0, 2, 4]:
        parallel = design + max(BACKEND, FRONTEND, MOBILE) + late
        print(f"contract {design} days, late changes {late}: parallel {parallel} days, saves {sequential - parallel}")

# 3. Drift check: compare what the implementation returned with the contract.
contract = [("id", "int"), ("total", "int"), ("status", "string"), ("created", "string")]
observed = [("id", "int"), ("total", "string"), ("status", "string"), ("extra", "string")]
seen = dict(observed)
known = {n for n, _ in contract}
drift = 0
for name, type_ in contract:
    if name not in seen:
        print(f"drift: {name} missing")
        drift += 1
    elif seen[name] != type_:
        print(f"drift: {name} expected {type_} got {seen[name]}")
        drift += 1
for name, _ in observed:
    if name not in known:
        print(f"drift: {name} undeclared")
        drift += 1
print(f"drift findings: {drift}")
