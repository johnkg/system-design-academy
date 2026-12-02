# Preference tuning in numbers: a Bradley-Terry preference, the DPO loss, and best-of-n against a flawed reward.
import math


def sigmoid(x):
    return 1 / (1 + math.exp(-x))


reward_a, reward_b = 1.2, 0.4
print(f"chance A is preferred to B: {sigmoid(reward_a - reward_b):.3f}")
print(f"chance B is preferred to A: {sigmoid(reward_b - reward_a):.3f}")


def dpo_loss(policy_chosen, policy_rejected, ref_chosen, ref_rejected, beta):
    """-log sigmoid(beta * ((policy - reference) on the chosen answer minus the same on the rejected one))."""
    margin = beta * ((policy_chosen - ref_chosen) - (policy_rejected - ref_rejected))
    return margin, -math.log(sigmoid(margin))


# Log-probabilities of the chosen and the rejected answer under the tuned model and under the frozen reference.
start_margin, start_loss = dpo_loss(-11.0, -11.5, -11.0, -11.5, 0.1)
margin, loss = dpo_loss(-10.0, -12.0, -11.0, -11.5, 0.1)
print(f"DPO at the start: margin {start_margin:.2f}, loss {start_loss:.3f}")
print(f"DPO after tuning: margin {margin:.2f}, loss {loss:.3f}")

# Best-of-n against a proxy reward that also pays for padding. Each candidate is (true quality, padding).
CANDIDATES = [(0.6, 0.0), (0.7, 0.0), (0.5, 0.4), (0.8, 0.0), (0.4, 0.8), (0.9, 0.0), (0.3, 1.0), (0.95, 0.0)]
for n in (1, 2, 4, 8):
    pool = CANDIDATES[:n]
    quality, padding = max(pool, key=lambda c: c[0] + c[1])  # the candidate with the highest proxy reward
    print(f"best of {n}: proxy reward {quality + padding:.2f}, true quality {quality:.2f}")
