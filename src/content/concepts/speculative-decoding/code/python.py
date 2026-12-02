# Expected tokens per round and speedup of speculative decoding, on fixed numbers so that the output is the same every run.


def expected_tokens(acceptance, gamma):
    """Expected tokens produced per target pass: (1 - a^(g+1)) / (1 - a)."""
    return (1 - acceptance ** (gamma + 1)) / (1 - acceptance)


def speedup(acceptance, gamma, draft_cost):
    """Tokens per round divided by the cost of a round in target passes."""
    return expected_tokens(acceptance, gamma) / (gamma * draft_cost + 1)


for acceptance, gamma, cost in ((0.8, 4, 0.05), (0.5, 4, 0.05), (0.8, 1, 0.05), (0.8, 8, 0.05), (0.8, 4, 0.30)):
    print(f"acceptance {acceptance:.1f}, draft length {gamma}, draft cost {cost:.2f}: {expected_tokens(acceptance, gamma):.3f} tokens per pass, speedup {speedup(acceptance, gamma, cost):.2f}")
