# Top-k routing for a mixture-of-experts layer, on fixed scores so that the output is the same every run.
import math

SCORES = [2.0, 1.0, 0.1, -1.0]
K = 2


def top_k_weights(scores, k):
    order = sorted(range(len(scores)), key=lambda i: -scores[i])[:k]  # the k highest scores
    exps = [math.exp(scores[i]) for i in order]  # softmax over only the chosen scores
    total = sum(exps)
    return order, [e / total for e in exps]


chosen, weights = top_k_weights(SCORES, K)
print("token 1 goes to " + ", ".join(f"expert {i} (weight {w:.3f})" for i, w in zip(chosen, weights)))

BATCH = [  # router scores for 8 tokens and 4 experts
    [2.0, 1.0, 0.1, -1.0], [1.5, 0.2, 1.1, -0.5], [0.3, 2.2, 0.1, 0.0], [1.8, 0.9, -0.2, 0.4],
    [2.4, -0.3, 0.5, 0.1], [0.2, 0.1, 1.9, 1.4], [1.1, 1.0, 0.9, 0.8], [2.0, 0.4, 0.3, 1.2],
]
load = [0, 0, 0, 0]
for row in BATCH:
    picked, _ = top_k_weights(row, K)
    for i in picked:
        load[i] += 1
print("load per expert: " + ", ".join(str(n) for n in load))

for capacity_factor in (1.0, 1.5):
    capacity = int(len(BATCH) * K / len(load) * capacity_factor)  # slots per expert
    dropped = sum(max(0, n - capacity) for n in load)
    print(f"capacity factor {capacity_factor}: {capacity} slots per expert, {dropped} routed tokens dropped")
