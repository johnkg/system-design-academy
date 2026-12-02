# The diffusion noise schedule and sampling cost, on fixed numbers so that the output is the same every run.
import math

T = 1000
BETAS = [0.0001 + (0.02 - 0.0001) * i / (T - 1) for i in range(T)]  # linear schedule, as in the DDPM paper

alpha_bar, signal = 1.0, {}
for t, beta in enumerate(BETAS, start=1):
    alpha_bar *= 1 - beta  # the share of the original image that is left after t steps
    if t in (100, 500, 1000):
        signal[t] = alpha_bar
for t, a in signal.items():
    print(f"step {t}: image share {math.sqrt(a):.3f}, noise share {math.sqrt(1 - a):.3f}")

x0, noise, t = 0.8, -0.5, 500
x_t = math.sqrt(signal[t]) * x0 + math.sqrt(1 - signal[t]) * noise
print(f"x0 {x0} with noise {noise} at step {t}: {x_t:.3f}")

predicted = -0.4
print(f"training loss for predicted noise {predicted}: {(noise - predicted) ** 2:.3f}")

MS_PER_CALL = 50
for steps in (1000, 50):
    print(f"{steps} steps: {steps} network calls, {steps * MS_PER_CALL / 1000:.1f} s per image")
