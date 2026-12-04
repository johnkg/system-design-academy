# Federated averaging and one differentially private SGD step, on fixed numbers so that the output is the same every run.
import math

# 1. FederatedAveraging: the server averages client models weighted by how many examples each client has.
clients = [(600, [1.0, 2.0]), (300, [2.0, 0.0]), (100, [4.0, 8.0])]
total = sum(n for n, _ in clients)
weighted = [sum(n * w[i] for n, w in clients) / total for i in range(2)]
plain = [sum(w[i] for _, w in clients) / len(clients) for i in range(2)]
print("weighted average " + ", ".join(f"{x:.3f}" for x in weighted))
print("plain average " + ", ".join(f"{x:.3f}" for x in plain))

# Local updates per round: u = E * n_k / B (the paper's Table 2 uses E = 20, B = 10, 600 examples per client).
E, B, N_K = 20, 10, 600
print(f"local updates per round {E * N_K // B}")
fedsgd_rounds, fedavg_rounds = 626, 18  # rounds to 99% on MNIST (IID), from the paper's Table 2
print(f"rounds {fedsgd_rounds} against {fedavg_rounds}, {fedsgd_rounds / fedavg_rounds:.1f}x fewer")

# 2. Clipping: each per-example gradient is scaled to norm at most C.
C = 1.0
grads = [[3.0, 4.0], [0.3, 0.4], [6.0, 8.0]]
clipped = []
for g in grads:
    norm = math.sqrt(sum(x * x for x in g))
    scale = 1 / max(1.0, norm / C)
    clipped.append([x * scale for x in g])
    print(f"gradient norm {norm:.1f} -> scale {scale:.2f} -> " + ", ".join(f"{x * scale:.2f}" for x in g))
summed = [sum(c[i] for c in clipped) for i in range(2)]
print("sum of clipped gradients " + ", ".join(f"{x:.2f}" for x in summed))

# 3. Noise scale: the Gaussian noise added to the sum has standard deviation sigma * C; the average divides by the lot size.
SIGMA, C, LOT, STEPS, Q = 4.0, 4.0, 600, 10000, 0.01
std_sum = SIGMA * C
std_avg = std_sum / LOT
print(f"noise std on the sum {std_sum:.1f}, after dividing by the lot size {LOT}: {std_avg:.3f}")

# Toy signal to noise: assume 100000 parameters and example gradients of norm 4 that all point the same way.
D, G = 100000, 4.0
ratio = std_sum * math.sqrt(D) / (LOT * min(G, C))
print(f"noise to signal per step {ratio:.2f}, after {STEPS} steps {ratio / math.sqrt(STEPS):.3f}")

# 4. Privacy cost grows like q * sqrt(T) / sigma (Theorem 1 of the paper, constants unknown): an index, not an epsilon.
def index(q, t, sigma):
    return (q * math.sqrt(t) / sigma) / (0.01 * math.sqrt(10000) / 4.0)

print(f"cost index {index(Q, STEPS, SIGMA):.2f} at {STEPS} steps, {index(Q, 4 * STEPS, SIGMA):.2f} at {4 * STEPS} steps")
print(f"paper epsilon 1.26 at 100 epochs, 2.55 at 400 epochs: ratio {2.55 / 1.26:.2f}")
print(f"paper, strong composition 9.34 against moments accountant 1.26: {9.34 / 1.26:.1f}x")
