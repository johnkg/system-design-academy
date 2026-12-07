# Universal scalability law toy model with fixed example parameters (not a measurement of any system). No randomness.
import math

SIGMA = 0.05   # contention: share of work that is serialised
KAPPA = 0.001  # coherency: cost of pairwise coordination
BASE = 1000    # requests per second on one node (example)


def f3(x):
    return f"{x:.3f}"


def amdahl(n, s):
    return 1 / (s + (1 - s) / n)


def usl(n, s, k):
    return n / (1 + s * (n - 1) + k * n * (n - 1))


# 1. Capacity C(n) for a few node counts, against Amdahl (kappa = 0) and the ideal line.
for n in [1, 2, 4, 8, 16, 32, 64, 128]:
    print(f"n {n}: ideal {f3(n)}, amdahl {f3(amdahl(n, SIGMA))}, usl {f3(usl(n, SIGMA, KAPPA))}, requests per second {f3(BASE * usl(n, SIGMA, KAPPA))}")

# 2. Amdahl ceiling and the peak of the full law.
peak = math.sqrt((1 - SIGMA) / KAPPA)
lo = math.floor(peak)
hi = lo + 1
best = lo if usl(lo, SIGMA, KAPPA) >= usl(hi, SIGMA, KAPPA) else hi
print(f"amdahl ceiling {f3(1 / SIGMA)}, peak n* {f3(peak)}, best whole node count {best} with C {f3(usl(best, SIGMA, KAPPA))}")

# 3. Fit sigma and kappa from measured throughput at n = 1, 4 and 16 (rounded to whole requests per second).
measured = {n: math.floor(BASE * usl(n, SIGMA, KAPPA) + 0.5) for n in [1, 4, 16]}
print("measured: " + ", ".join(f"n {n} = {x}" for n, x in measured.items()))


# With y = n / C - 1 we have y / (n - 1) = sigma + kappa n, a straight line in n.
def point(n):
    return (n / (measured[n] / measured[1]) - 1) / (n - 1)


kappa_fit = (point(16) - point(4)) / (16 - 4)
sigma_fit = point(4) - kappa_fit * 4
print(f"fitted sigma {f3(sigma_fit)}, kappa {f3(kappa_fit)}, peak n* {f3(math.sqrt((1 - sigma_fit) / kappa_fit))}")

# 4. Design response: split one coordination group of 64 nodes into 4 independent shards of 16.
one = BASE * usl(64, SIGMA, KAPPA)
four = 4 * BASE * usl(16, SIGMA, KAPPA)
print(f"one group of 64: {f3(one)} requests per second; 4 shards of 16: {f3(four)} requests per second")
