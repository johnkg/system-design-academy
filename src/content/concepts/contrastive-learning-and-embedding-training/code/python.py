# InfoNCE on a fixed tiny similarity matrix, with in-batch negatives, a temperature and a batch size sweep. Same numbers every run.
import math

# Cosine similarity of 4 queries (rows) with 4 passages (columns). The positive for query i is passage i.
S = [
    [0.80, 0.30, 0.10, 0.20],
    [0.25, 0.70, 0.60, 0.15],  # passage 2 is a hard negative for query 1
    [0.05, 0.35, 0.75, 0.30],
    [0.20, 0.10, 0.40, 0.65],
]
N = len(S)


def row_loss(row, positive, temperature):
    # cross entropy of picking the positive out of the row: -log softmax(row / temperature)[positive]
    exps = [math.exp(s / temperature) for s in row]
    return -math.log(exps[positive] / sum(exps))


def batch_loss(matrix, temperature):
    rows = [row_loss(matrix[i], i, temperature) for i in range(len(matrix))]
    return sum(rows) / len(rows)


for i in range(N):
    print(f"query {i}: loss {row_loss(S[i], i, 0.1):.3f} at temperature 0.1")

for temperature in (0.05, 0.1, 0.5, 1.0):
    print(f"mean loss at temperature {temperature:.2f}: {batch_loss(S, temperature):.3f}")
print(f"loss of a model that cannot tell passages apart, log N: {math.log(N):.3f}")

# Symmetric version: average the loss over rows (query to passage) and columns (passage to query).
transposed = [[S[j][i] for j in range(N)] for i in range(N)]
symmetric = (batch_loss(S, 0.1) + batch_loss(transposed, 0.1)) / 2
print(f"symmetric loss at temperature 0.1: {symmetric:.3f}")

# Batch size: positive similarity 0.8, every in-batch negative 0.3, temperature 0.1.
for batch in (2, 8, 32, 128):
    row = [0.8] + [0.3] * (batch - 1)
    loss = row_loss(row, 0, 0.1)
    print(f"batch {batch}: loss {loss:.3f}, probability on positive {math.exp(-loss):.3f}, log N {math.log(batch):.3f}")

# One hard negative at 0.6 in a batch of 32.
row = [0.8, 0.6] + [0.3] * 30
print(f"batch 32 with one hard negative at 0.6: loss {row_loss(row, 0, 0.1):.3f}")
