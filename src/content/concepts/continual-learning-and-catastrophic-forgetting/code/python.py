# A two-task toy model with one shared weight, an EWC-style quadratic penalty, replay, and two small calculations, on fixed numbers.
# Task A wants the weight at 1, task B wants it at 3. Losses: A = (F / 2) * (w - 1)^2 with F = 2, B = (w - 3)^2.
FISHER = 2.0
A_BEST, B_BEST = 1.0, 3.0


def loss_a(w):
    return FISHER / 2 * (w - A_BEST) ** 2


def loss_b(w):
    return (w - B_BEST) ** 2


def with_penalty(lam):
    # Minimize loss_b(w) + (lam / 2) * FISHER * (w - A_BEST)^2. Setting the derivative to zero gives:
    c = lam * FISHER / 2
    return (B_BEST + c * A_BEST) / (1 + c)


w0 = A_BEST
print(f"after task A: w {w0:.2f}, task A loss {loss_a(w0):.2f}, task B loss {loss_b(w0):.2f}")
for lam in (0, 1, 10):
    w = with_penalty(lam)
    print(f"penalty {lam}: w {w:.2f}, task A loss {loss_a(w):.2f}, task B loss {loss_b(w):.2f}")

# Replay: train on a mix, 25 percent task A and 75 percent task B. The mix is minimized at w = 3 - 2 * p.
p = 0.25
w = B_BEST - (B_BEST - A_BEST) * p
print(f"replay {int(p * 100)} percent: w {w:.2f}, task A loss {loss_a(w):.2f}, task B loss {loss_b(w):.2f}")

# A Fisher-style importance: the mean of squared per-example gradients of the loss for one weight.
grads = [0.5, -1.5, 2.0, -1.0]
fisher = sum(g * g for g in grads) / len(grads)
print(f"importance from squared gradients: {fisher:.3f}")

# LoRA parameter count for one 4096 by 4096 matrix at rank 16.
d, k, r = 4096, 4096, 16
full, lora = d * k, d * r + r * k
print(f"full {full}, LoRA {lora}, share {100 * lora / full:.2f} percent")
