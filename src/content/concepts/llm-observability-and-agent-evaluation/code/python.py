# A trace as spans with tokens, latency and cost, the compounding of per-step reliability and a sampled eval set, on fixed numbers so that the output is the same every run.

# Prices in micro-dollars per token (illustrative).
PRICE_IN, PRICE_OUT = 3, 15

SPANS = [
    # name, kind, latency in ms, input tokens, output tokens
    ("retrieve_order", "retrieval", 120, 0, 0),
    ("llm_plan", "model", 900, 1800, 150),
    ("refund_tool", "tool", 200, 0, 0),
    ("llm_answer", "model", 1100, 2300, 220),
]

total_ms, total_cost = 0, 0
costs = {}
for name, kind, ms, tin, tout in SPANS:
    cost = tin * PRICE_IN + tout * PRICE_OUT
    costs[name] = cost
    total_ms += ms
    total_cost += cost
    print(f"{name} ({kind}): {ms} ms, {tin} in, {tout} out, {cost} micro-dollars")
print(f"run: {total_ms} ms, {total_cost} micro-dollars")
print(f"llm_answer share of cost: {100 * costs['llm_answer'] / total_cost:.1f} percent")

# Compounding, assuming every step and every run is independent.
p, n, k = 0.95, 10, 8
one_run = p ** n
print(f"per-step {p:.2f}, steps {n}: one run succeeds {one_run:.3f}")
print(f"all {k} runs (pass^k): {one_run ** k:.3f}")
print(f"at least one of {k} (pass@k): {1 - (1 - one_run) ** k:.3f}")

# Sampling production traces into an eval set.
traces, flagged, random_percent = 5000, 150, 2
random_slice = (traces - flagged) * random_percent // 100
print(f"candidates: {flagged} flagged + {random_slice} random = {flagged + random_slice}")
