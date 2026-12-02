# Success of a single chain and of a step-by-step search, on fixed numbers so that the output is the same every run.
P_STEP = 0.7   # chance that one proposed candidate is correct
STEPS = 4
EVALUATIONS = 3  # evaluation samples per candidate


def chain(p, steps):
    return p ** steps


def search(p, steps, breadth, reliability):
    """Each step proposes `breadth` candidates; the verifier picks a correct one, when there is one, with probability `reliability`."""
    some_correct = 1 - (1 - p) ** breadth
    step = some_correct * (reliability if breadth > 1 else 1.0)
    return step ** steps


def calls(steps, breadth):
    return steps * breadth * (1 + EVALUATIONS)


print(f"single chain of {STEPS} steps: {chain(P_STEP, STEPS):.3f}, 1 call")
for breadth, reliability in ((1, 1.0), (3, 1.0), (5, 1.0), (5, 0.9), (5, 0.7)):
    print(f"breadth {breadth}, verifier {reliability:.1f}: success {search(P_STEP, STEPS, breadth, reliability):.3f}, {calls(STEPS, breadth)} calls")
