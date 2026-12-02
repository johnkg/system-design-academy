# Win-rate interval, contamination inflation and pass^k, on fixed numbers so that the output is the same every run.
import math


def win_rate_interval(wins, n):
    p = wins / n
    half = 1.96 * math.sqrt(p * (1 - p) / n)
    return p - half, p + half


for wins, n in ((60, 100), (240, 400)):
    low, high = win_rate_interval(wins, n)
    print(f"win rate {wins}/{n}: 95% interval {100 * low:.1f} to {100 * high:.1f} percent")


def reported_score(true_skill, leaked):
    return (1 - leaked) * true_skill + leaked


for leaked in (0.0, 0.2, 0.5):
    print(f"true skill 0.60, leaked {leaked:.1f}: reported {reported_score(0.60, leaked):.2f}")

for k in (1, 4, 8):
    print(f"success 0.90 per run, pass^{k}: {0.90 ** k:.3f}")
