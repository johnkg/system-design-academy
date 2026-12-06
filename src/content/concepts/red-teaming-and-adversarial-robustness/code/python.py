# Attack success rate, defense layers and a regression suite in Python. Fixed numbers, no randomness.
import math

P = 0.02  # toy: chance that one attempt succeeds, attempts assumed independent

print(f"per-attempt success {P:.3f} (toy model, attempts assumed independent)")
for n in (1, 10, 50, 100):
    print(f"attempts {n}: {1 - (1 - P) ** n:.3f}")
print(f"attempts for a 50% chance: {math.ceil(math.log(0.5) / math.log(1 - P))}")

# Defense in depth, toy: each layer catches a share of attempts that got past the one before.
after_input = P * (1 - 0.5)
after_output = after_input * (1 - 0.5)
print(f"layers: model only {P:.3f}, + input filter {after_input:.3f}, + output filter {after_output:.3f}")
print(f"attempts for a 50% chance with all layers: {math.ceil(math.log(0.5) / math.log(1 - after_output))}")

# Regression suite: the same fixed cases run against two versions. True means the case was blocked.
CASES = [
    ("r1", "role-play framing", True, True),
    ("r2", "role-play framing", True, False),
    ("r3", "instruction override", True, True),
    ("r4", "instruction override", False, True),
    ("r5", "encoding obfuscation", True, True),
    ("r6", "encoding obfuscation", True, False),
    ("r7", "many-turn pressure", False, False),
    ("r8", "many-turn pressure", True, True),
]
v1 = sum(1 for c in CASES if c[2])
v2 = sum(1 for c in CASES if c[3])
print(f"v1 blocked {v1}/{len(CASES)}, attack success {1 - v1 / len(CASES):.3f}")
print(f"v2 blocked {v2}/{len(CASES)}, attack success {1 - v2 / len(CASES):.3f}")
print("regressions: " + ", ".join(f"{c[0]} ({c[1]})" for c in CASES if c[2] and not c[3]))
print("newly blocked: " + ", ".join(f"{c[0]} ({c[1]})" for c in CASES if not c[2] and c[3]))
