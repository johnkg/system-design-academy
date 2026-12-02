# Majority voting over sampled answers, on fixed numbers so that the output is the same every run.
from collections import Counter
from math import comb

# Five sampled chains of thought ended in these final answers.
answers = ["42", "42", "41", "42", "40"]
counts = Counter(answers)
winner, votes = counts.most_common(1)[0]
print(f"votes: {', '.join(f'{a} x{n}' for a, n in sorted(counts.items(), reverse=True))}")
print(f"majority answer: {winner} with {votes} of {len(answers)} votes")


def majority_accuracy(p, k):
    """Chance that more than half of k independent samples are right, when there are two possible answers."""
    return sum(comb(k, j) * p**j * (1 - p) ** (k - j) for j in range(k // 2 + 1, k + 1))


for p in (0.6, 0.4):
    row = ", ".join(f"{k} samples {majority_accuracy(p, k):.3f}" for k in (1, 3, 5, 9))
    print(f"each sample right with probability {p}: {row}")

TOKENS_PER_CHAIN = 300
print(f"cost of 5 chains: {5 * TOKENS_PER_CHAIN} tokens, {5}x one chain")
