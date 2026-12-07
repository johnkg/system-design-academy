# Cells and shuffle sharding with fixed toy numbers: 1000 customers, no randomness.
from math import comb

CUSTOMERS = 1000


def hash_id(i):
    return (i * 2654435761) % 4294967296


def cell_of(i, cells):
    return (hash_id(i) // 65536) % cells


def count_in(cells, cell):
    return sum(1 for i in range(CUSTOMERS) if cell_of(i, cells) == cell)


# 1. One cell fails: the customers mapped to it are affected, the others are not.
for cells in (1, 2, 4, 8, 16):
    hit = count_in(cells, 0)
    print(f"cells {cells}: cell 0 fails, {hit} of {CUSTOMERS} customers affected ({hit / CUSTOMERS:.3f})")

# 2. A bad version that breaks its cell, rolled out to 8 cells.
first = count_in(8, 0)
print(f"bad deploy, all at once: {CUSTOMERS} affected; one cell first: {first} affected, deploy stops")

# 3. Cost of duplicated capacity: demand 800 units, 100 per worker, 25% headroom, 1 spare worker per cell.
demand = 800
for cells in (1, 2, 4, 8, 16):
    a = demand * 125
    b = cells * 100 * 100
    per_cell = (a + b - 1) // b + 1
    print(f"cells {cells}: {per_cell} workers per cell, {per_cell * cells} workers in total")

# 4. Shuffle sharding: 8 workers, each customer gets a shard of 2.
shards = comb(8, 2)
overlap = 1 - comb(6, 2) / shards
print(f"8 workers, shard of 2: {shards} shards, two customers share both workers with probability {1 / shards:.3f}, share at least one with {overlap:.3f}")
print(f"100 workers, shard of 5: {comb(100, 5)} shards")

# 5. A poison-pill request from one customer kills every worker it reaches (expected values over 999 other customers).
print(f"poison pill, 8 cells: {count_in(8, 0)} customers in its cell lose service")
print(f"poison pill, shuffle sharding: {999 * (1 / shards):.3f} others lose all workers, {999 * overlap:.3f} others lose at least one")
