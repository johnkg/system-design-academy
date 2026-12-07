# Without the pattern: every expensive service is built at startup, used or not.

services = [
    ("search index", 50),
    ("report engine", 80),
    ("pdf renderer", 120),
]

paid = 0
for name, cost in services:
    print(f"startup: build {name} (cost {cost})")
    paid += cost
print(f"startup cost paid: {paid}")
print("request: uses search index")
print(f"cost of things never used: {paid - services[0][1]}")
