# A confidence gate with its cost, and a write action that runs once, in Python.
# Bands of questions by the assistant's confidence: (lowest confidence in hundredths, questions, percent answered correctly).
BANDS = [(90, 400, 97), (70, 300, 85), (50, 200, 60), (0, 100, 25)]
WRONG_COST, HANDOFF_COST = 15, 4  # dollars for a wrong answer shown to a customer, and for a hand-off to a person


def run_gate(threshold):
    answered = sum(q for low, q, _ in BANDS if low >= threshold)
    correct = sum(q * pct // 100 for low, q, pct in BANDS if low >= threshold)
    total = sum(q for _, q, _ in BANDS)
    wrong, handed = answered - correct, total - answered
    return answered, wrong, handed, wrong * WRONG_COST + handed * HANDOFF_COST


print(f"per {sum(q for _, q, _ in BANDS)} conversations: a wrong answer costs ${WRONG_COST}, a hand-off costs ${HANDOFF_COST}")
best = None
for label, threshold in (("no gate", 0), ("gate 0.5", 50), ("gate 0.7", 70), ("gate 0.9", 90)):
    answered, wrong, handed, cost = run_gate(threshold)
    print(f"{label}: answered {answered}, wrong {wrong}, handed to a human {handed}, cost ${cost}")
    if best is None or cost < best[1]:
        best = (label, cost)
print(f"cheapest: {best[0]} at ${best[1]}")

# A write action runs once, even if the model or the network retries the call.
done = {}


def start_return(order, key):
    if key in done:
        return f"return for order {order}: already started, nothing repeated"
    done[key] = order
    return f"return for order {order}: started"


print(start_return(4821, "k-1"))
print(start_return(4821, "k-1"))
