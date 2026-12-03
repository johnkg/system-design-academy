# Two-stage budget, recall of the best item and in-batch negatives with a logQ correction, on fixed numbers so that the output is the same every run.
import math

CATALOG = 10_000_000
COST_US = 50          # illustrative ranker cost per item, in microseconds
ANN_RECALL = 0.95     # assumed chance that the index returns an item it should
MEAN_RANK = 150.0     # assumed: the best item's rank under the towers is exponential with this mean
USER_TOWER_MS = 3.0
ANN_MS = 5.0

print(f"score every item: {CATALOG} items x {COST_US} us = {CATALOG * COST_US / 1e6:.1f} s")
for k in (100, 500, 2000):
    ranker_ms = k * COST_US / 1000
    total_ms = USER_TOWER_MS + ANN_MS + ranker_ms
    tower = 1 - math.exp(-k / MEAN_RANK)
    print(f"K={k}: ranker {ranker_ms:.1f} ms, total {total_ms:.1f} ms, tower recall {tower * 100:.1f}%, best item kept {tower * ANN_RECALL * 100:.1f}%")

# In-batch negatives: a batch of B user and item pairs gives a B x B score matrix.
Q = [[1.0, 0.0], [0.8, 0.6], [0.0, 1.0], [0.6, 0.8]]
P = [[0.9, 0.1], [0.7, 0.5], [0.1, 0.9], [0.5, 0.7]]
POP = [0.4, 0.3, 0.2, 0.1]  # chance that each item is sampled into a batch
B = len(Q)
S = [[sum(a * b for a, b in zip(q, p)) for p in P] for q in Q]


def mean_loss(correct):
    total = 0.0
    for i in range(B):
        logits = [S[i][j] - (math.log(POP[j]) if correct else 0.0) for j in range(B)]
        denom = sum(math.exp(z) for z in logits)
        total += -math.log(math.exp(logits[i]) / denom)
    return total / B


print(f"batch {B}: {B * B} scored pairs, {B - 1} negatives per user")
print("diagonal scores: " + ", ".join(f"{S[i][i]:.2f}" for i in range(B)))
print(f"in-batch loss {mean_loss(False):.3f}, with logQ correction {mean_loss(True):.3f}")
