# A document funnel with cost per token, MinHash banding odds and a lineage lookup, in Python.
# The keep rates and costs are an example, not measurements. Everything is integer arithmetic or rounded to thousandths,
# so every language prints the same numbers.
START_DOCS, TOKENS_PER_DOC = 10_000_000, 800
STAGES = [  # name, percent kept, dollars per million documents entering the stage
    ("extract text", 80, 40),
    ("language and quality", 40, 15),
    ("PII, license and exclusions", 90, 20),
    ("exact duplicates", 75, 3),
    ("near duplicates", 70, 50),
    ("decontamination", 99, 6),
]

docs, total_micro = START_DOCS, 0
print(f"documents in: {docs:,}")
for name, keep, cost in STAGES:
    micro = docs * cost  # millionths of a dollar
    total_micro += micro
    docs = docs * keep // 100
    print(f"{name}: keeps {keep}%, {docs:,} documents left, cost ${micro // 1_000_000:,}")
tokens = docs * TOKENS_PER_DOC
print(f"output: {docs:,} documents, {tokens:,} tokens, total cost ${total_micro // 1_000_000:,}")
print(f"cost per billion tokens: ${total_micro * 1000 // tokens:,}")
print(f"near-duplicate stage run first on every document: ${START_DOCS * 50 // 1_000_000:,}")


# MinHash LSH: a pair is compared only if all rows of at least one band match.
def candidate_odds(s, bands, rows):
    return 1 - (1 - s ** rows) ** bands


for bands, rows in ((16, 8), (32, 4)):
    cells = []
    for k in (50, 60, 70, 80, 90):
        v = int(candidate_odds(k / 100, bands, rows) * 1000 + 0.5)
        cells.append(f"{k / 100:.1f} -> {v // 1000}.{v % 1000:03d}")
    print(f"{bands} bands x {rows} rows ({bands * rows} hashes), chance a pair becomes a candidate: " + ", ".join(cells))


# Dataset version id: a hash of the exact inputs and settings.
def fnv1a(text):
    h = 0x811C9DC5
    for b in text.encode():
        h ^= b
        h = (h * 0x01000193) & 0xFFFFFFFF
    return f"{h:08x}"


print("dataset version id:", fnv1a("snapshot=2026-03;minhash=16x8;exclude=v12;decon=v4"))
print("same settings again:", fnv1a("snapshot=2026-03;minhash=16x8;exclude=v12;decon=v4"))
print("exclusion list v13:", fnv1a("snapshot=2026-03;minhash=16x8;exclude=v13;decon=v4"))

# Lineage: which dataset versions contain a shard, and which models were trained on them.
VERSIONS = {"v1": ["s0", "s1", "s2", "s3"], "v2": ["s0", "s1", "s3", "s4"], "v3": ["s0", "s1", "s4", "s5"]}
MODELS = [("base-1", "v1"), ("base-2", "v2"), ("chat-2", "v3")]
for shard in ("s2", "s4"):
    found = [v for v, shards in VERSIONS.items() if shard in shards]
    trained = [m for m, v in MODELS if v in found]
    print(f"takedown hits shard {shard}: in {', '.join(found)}; models: {', '.join(trained)}")
