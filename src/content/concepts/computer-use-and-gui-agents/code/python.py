# A GUI agent on fixed toy numbers: clicking by coordinates, and what an observation costs per step.
# Screen elements as a list of boxes: name, left, top, width, height (pixels).
ELEMENTS = [
    ("Search box", 100, 20, 300, 30),
    ("Search button", 410, 20, 80, 30),
    ("Cancel button", 495, 20, 80, 30),
]


# Pixel grounding: the model predicts a point, and the click lands on whatever is under it.
def hit(x, y):
    for name, left, top, width, height in ELEMENTS:
        if left <= x < left + width and top <= y < top + height:
            return name
    return "nothing"


# Tree grounding: the model names an element, and the program looks it up in the tree.
def by_name(name):
    return next(e for e in ELEMENTS if e[0] == name)


target = by_name("Search button")
center_x = target[1] + target[3] // 2  # 450
center_y = target[2] + target[4] // 2  # 35
print(f"target: {target[0]}, centre ({center_x}, {center_y})")
for offset in [0, 20, 50]:
    print(f"  predicted point off by {offset} px: click lands on {hit(center_x + offset, center_y)}")
print(f"  by name from the tree: {by_name('Search button')[0]}")

# Toy cost of one observation: tokens, input price and delay are assumptions, not measurements.
PRICE_PER_MILLION = 3  # dollars per million input tokens (toy)
OBSERVATIONS = [("screenshot", 1500), ("tree", 6000), ("both", 7500)]
ACTION_SECONDS = 0.5  # running the click or keypress (toy)


def model_seconds(tokens):
    return 1 + tokens / 2000  # fixed delay plus reading time (toy)


print("per step (toy): tokens, dollars, seconds")
for name, tokens in OBSERVATIONS:
    dollars = tokens * PRICE_PER_MILLION / 1e6
    print(f"  {name}: {tokens} tokens, {dollars:.4f} dollars, {model_seconds(tokens) + ACTION_SECONDS:.2f} s")

# Errors compound: a step needs the right target (grounding) and the right decision, assumed independent.
grounding, decision = 0.9, 0.97
step = grounding * decision
print(f"per-step success {step:.3f} (grounding {grounding} x decision {decision})")
for n in [5, 10, 20]:
    print(f"  {n} steps: task success {step ** n:.3f}")
tokens10 = 1500 * 10
print(f"10 steps with screenshots: {tokens10} tokens, {tokens10 * PRICE_PER_MILLION / 1e6:.3f} dollars, {10 * (model_seconds(1500) + ACTION_SECONDS):.1f} s")
