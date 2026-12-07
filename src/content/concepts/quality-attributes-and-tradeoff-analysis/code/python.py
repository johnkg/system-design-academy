# Quality attributes and trade-off analysis: weighted scoring of three candidate designs. All numbers are toy examples.
# Look for: the winner changes when the weights change, and in the "Even" weights it flips after only 4 points move from cost to modifiability.
ATTRIBUTES = ["latency", "availability", "modifiability", "cost", "security", "operability"]
# Scores 1 to 10, higher is better for the user of the design (so a high cost score means cheap).
DESIGNS = [
    ("Single deployable", [8, 4, 5, 9, 6, 9]),
    ("Services and events", [5, 9, 9, 3, 6, 4]),
    ("Replicated and cached", [9, 8, 5, 5, 7, 6]),
]
# Weights are whole points that add up to 100.
SCENARIOS = [
    ("Flash sale", [35, 30, 5, 10, 10, 10]),
    ("Lean startup", [10, 10, 15, 35, 10, 20]),
    ("Fast-changing product", [5, 15, 45, 5, 10, 20]),
    ("Even", [17, 17, 17, 17, 16, 16]),
]


# Totals stay in whole numbers (score times points) and are divided by 100 only when printed.
def totals(weights):
    return [sum(s * w for s, w in zip(scores, weights)) for _, scores in DESIGNS]


def rank(weights):
    t = totals(weights)
    order = sorted(range(len(t)), key=lambda i: -t[i])
    return t, DESIGNS[order[0]][0], (t[order[0]] - t[order[1]]) / 100


def show(n):
    return f"{n / 100:.3f}"


def cells(t):
    return " | ".join(f"{name} {show(t[i])}" for i, (name, _) in enumerate(DESIGNS))


for name, weights in SCENARIOS:
    t, winner, margin = rank(weights)
    print(f"{name}: {cells(t)} | winner {winner} by {margin:.3f}")

# Sensitivity: take the "Even" weights and move k points from cost to modifiability.
even = SCENARIOS[3][1]
first = -1
base = rank(even)[1]
for k in range(7):
    w = list(even)
    w[3] -= k
    w[2] += k
    t, winner, margin = rank(w)
    if first < 0 and winner != base:
        first = k
    print(f"Even, move {k} points from cost to modifiability: {cells(t)} | winner {winner} by {margin:.3f}")
print(f"Winner changes from {base} after {first} points.")
