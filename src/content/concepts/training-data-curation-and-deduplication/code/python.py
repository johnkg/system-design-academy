# Toy near-duplicate detection (word 3-shingles, MinHash), the banding curve, and a token budget, on fixed inputs.
import math

DOCS = {
    "A": "the quick brown fox jumps over the lazy dog near the river bank today",
    "B": "the quick brown fox jumps over the lazy dog near the river bank tonight",
    "C": "stock markets rallied on tuesday as investors weighed new inflation data",
}
PRIME = 1009
NUM_HASHES = 128


def shingles(text, n=3):
    words = text.split()
    return {" ".join(words[i:i + n]) for i in range(len(words) - n + 1)}


def jaccard(a, b):
    return len(a & b) / len(a | b)


ids = {}
sets = {}
for name, text in DOCS.items():
    sets[name] = shingles(text)
    for s in sorted(sets[name]):
        ids.setdefault(s, len(ids))


def signature(shingle_set):
    sig = []
    for i in range(NUM_HASHES):
        a = 1 + (37 * i) % (PRIME - 1)
        b = (91 * i + 13) % PRIME
        sig.append(min((a * ids[s] + b) % PRIME for s in shingle_set))
    return sig


sigs = {name: signature(s) for name, s in sets.items()}
for x, y in (("A", "B"), ("A", "C")):
    exact = jaccard(sets[x], sets[y])
    estimate = sum(p == q for p, q in zip(sigs[x], sigs[y])) / NUM_HASHES
    print(f"{x} vs {y}: exact Jaccard {exact:.3f}, MinHash estimate with {NUM_HASHES} hashes {estimate:.3f}")

# Probability that a pair becomes a candidate: 1 - (1 - s^b)^r with r = 450 bands of b = 20 hashes each (Lee et al.'s notation; many textbooks swap the letters).
B, R = 20, 450
for s in (0.5, 0.7, 0.8, 0.9):
    p = 1 - (1 - s ** B) ** R
    print(f"similarity {s:.1f}: candidate probability {100 * p:.1f} percent")

# Token budget (illustrative numbers): duplicated share of the crawl and the passes over unique text.
raw, dup_percent, budget = 1000, 7, 1500
unique = raw * (100 - dup_percent) // 100
print(f"crawl {raw}B tokens, {dup_percent} percent in repeats: {unique}B unique")
print(f"budget {budget}B tokens: {budget / raw:.2f} passes over raw, {budget / unique:.2f} passes over unique")

# Mixture weights on The Pile for two domains (DoReMi paper, Table 1), applied to a 100B token budget.
total = 100
weights = {"Pile-CC": (0.1121, 0.6057), "ArXiv": (0.1052, 0.0036)}
for name, (baseline, doremi) in weights.items():
    print(f"{name}: baseline {total * baseline:.1f}B tokens, DoReMi {total * doremi:.1f}B tokens")
