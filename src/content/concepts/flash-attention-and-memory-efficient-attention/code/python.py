# Exact attention for one query, computed block by block with a running softmax, on fixed numbers.
import math

SCORES = [1.0, 0.5, 2.0, -1.0, 3.0, 0.1]  # scores of one query against 6 positions
VALUES = [1.0, 2.0, 3.0, 4.0, 5.0, 6.0]   # one number of value per position, to keep the example small
BLOCK = 2

# Standard attention: the softmax over the whole row at once.
biggest = max(SCORES)
exps = [math.exp(s - biggest) for s in SCORES]
standard = sum(e * v for e, v in zip(exps, VALUES)) / sum(exps)
print(f"standard attention output: {standard:.3f}")

# Block by block: keep a running maximum, a running sum and a running weighted output.
running_max, running_sum, running_out = -math.inf, 0.0, 0.0
for start in range(0, len(SCORES), BLOCK):
    block, values = SCORES[start:start + BLOCK], VALUES[start:start + BLOCK]
    new_max = max(running_max, max(block))
    scale = 0.0 if running_max == -math.inf else math.exp(running_max - new_max)  # shrink what we had
    running_sum = running_sum * scale + sum(math.exp(s - new_max) for s in block)
    running_out = running_out * scale + sum(math.exp(s - new_max) * v for s, v in zip(block, values))
    running_max = new_max
    print(f"block {start // BLOCK + 1}: max {running_max:.1f}, scale {scale:.3f}, sum {running_sum:.3f}, output so far {running_out / running_sum:.3f}")

tiled = running_out / running_sum
print(f"block by block output: {tiled:.3f}")
print(f"same as standard: {abs(tiled - standard) < 1e-9}")
