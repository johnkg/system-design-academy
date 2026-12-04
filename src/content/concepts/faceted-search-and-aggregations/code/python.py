# Facet counts over columnar field values with filter bitsets, multi-select semantics and a per-shard top-k merge, on a fixed catalog.
BRAND = ["acme", "acme", "acme", "bolt", "bolt", "bolt", "bolt", "core", "core", "core", "acme", "bolt"]
COLOR = ["black", "white", "black", "black", "red", "white", "black", "red", "white", "black", "red", "black"]
COLUMNS = {"brand": BRAND, "color": COLOR}
N = len(BRAND)


def filter_bits(column, value):
    # A filter is a bitset over document ids. It does not score, so it can be cached and reused.
    return [1 if v == value else 0 for v in column]


def and_bits(masks):
    bits = [1] * N
    for m in masks:
        bits = [a & b for a, b in zip(bits, m)]
    return bits


def count_facet(column, bits, rows=None):
    # Walk the column (doc values) once and count the values of documents whose bit is set.
    counts = {}
    for i in (range(N) if rows is None else rows):
        if bits[i]:
            counts[column[i]] = counts.get(column[i], 0) + 1
    return counts


def fmt(counts):
    return " ".join(f"{k}={v}" for k, v in sorted(counts.items(), key=lambda kv: (-kv[1], kv[0])))


def run(filters):
    masks = {f: filter_bits(COLUMNS[f], v) for f, v in filters.items()}
    hits = and_bits(list(masks.values()))
    print(f"filters {' '.join(f'{f}={v}' for f, v in filters.items())} -> {sum(hits)} of {N} match")
    for field in COLUMNS:
        naive = count_facet(COLUMNS[field], hits)
        # Multi-select: leave this facet's own filter out of the bits used to count it.
        others = and_bits([m for f, m in masks.items() if f != field])
        multi = count_facet(COLUMNS[field], others)
        print(f"  {field} facet over result: {fmt(naive)}")
        print(f"  {field} facet multi-select: {fmt(multi)}")


def merged_top_k(shards, k):
    merged = {}
    for s in range(shards):
        rows = [i for i in range(N) if i % shards == s]
        local = count_facet(BRAND, [1] * N, rows)
        for key, c in sorted(local.items(), key=lambda kv: (-kv[1], kv[0]))[:k]:
            merged[key] = merged.get(key, 0) + c
    return merged


run({"color": "black"})
run({"color": "black", "brand": "bolt"})
exact = count_facet(BRAND, [1] * N)
print(f"brand exact: {fmt(exact)}")
for k in (1, 2):
    print(f"3 shards, top-{k} per shard: {fmt(merged_top_k(3, k))}")
