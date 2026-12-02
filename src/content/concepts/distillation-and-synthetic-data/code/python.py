# Soft targets with a temperature, the distillation loss and a filtering funnel, on fixed numbers so that the output is the same every run.
import math


def softmax(logits, temperature=1.0):
    exps = [math.exp(z / temperature) for z in logits]
    total = sum(exps)
    return [e / total for e in exps]


TEACHER = [5.0, 2.0, -1.0]
STUDENT = [3.0, 2.0, 0.0]
T = 4.0

for temp in (1.0, T):
    print(f"teacher at T={temp:.0f}: " + ", ".join(f"{p:.3f}" for p in softmax(TEACHER, temp)))

soft_t, soft_s = softmax(TEACHER, T), softmax(STUDENT, T)
kl = sum(t * math.log(t / s) for t, s in zip(soft_t, soft_s))
hard = -math.log(softmax(STUDENT, 1.0)[0])  # the true label is class 0
ALPHA = 0.5
total = ALPHA * T * T * kl + (1 - ALPHA) * hard
print(f"soft loss (KL at T={T:.0f}) {kl:.3f}, scaled by T squared = {T * T:.0f}: {T * T * kl:.3f}")
print(f"hard loss {hard:.3f}, combined with alpha {ALPHA}: {total:.3f}")

# Filtering generated examples (illustrative rates).
generated = 1000
after_duplicates = generated - generated * 15 // 100
after_invalid = after_duplicates - after_duplicates * 10 // 100
print(f"generated {generated}, after duplicates {after_duplicates}, after invalid {after_invalid}")

# Weights in 16 bits take 2 bytes per parameter.
for name, billions in (("teacher", 70), ("student", 7)):
    print(f"{name}: {billions}B parameters, {2 * billions} GB of weights")
