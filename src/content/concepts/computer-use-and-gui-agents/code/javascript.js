// A GUI agent on fixed toy numbers: clicking by coordinates, and what an observation costs per step.
// Screen elements as a list of boxes: name, left, top, width, height (pixels).
const ELEMENTS = [
  ["Search box", 100, 20, 300, 30],
  ["Search button", 410, 20, 80, 30],
  ["Cancel button", 495, 20, 80, 30],
];

// Pixel grounding: the model predicts a point, and the click lands on whatever is under it.
function hit(x, y) {
  const found = ELEMENTS.find(([, l, t, w, h]) => x >= l && x < l + w && y >= t && y < t + h);
  return found ? found[0] : "nothing";
}

// Tree grounding: the model names an element, and the program looks it up in the tree.
const byName = (name) => ELEMENTS.find(([n]) => n === name);

const target = byName("Search button");
const centerX = target[1] + target[3] / 2; // 450
const centerY = target[2] + target[4] / 2; // 35
console.log(`target: ${target[0]}, centre (${centerX}, ${centerY})`);
for (const offset of [0, 20, 50]) {
  console.log(`  predicted point off by ${offset} px: click lands on ${hit(centerX + offset, centerY)}`);
}
console.log(`  by name from the tree: ${byName("Search button")[0]}`);

// Toy cost of one observation: tokens, input price and delay are assumptions, not measurements.
const PRICE_PER_MILLION = 3; // dollars per million input tokens (toy)
const OBSERVATIONS = [["screenshot", 1500], ["tree", 6000], ["both", 7500]];
const modelSeconds = (tokens) => 1 + tokens / 2000; // fixed delay plus reading time (toy)
const ACTION_SECONDS = 0.5; // running the click or keypress (toy)
console.log("per step (toy): tokens, dollars, seconds");
for (const [name, tokens] of OBSERVATIONS) {
  const dollars = (tokens * PRICE_PER_MILLION) / 1e6;
  console.log(`  ${name}: ${tokens} tokens, ${dollars.toFixed(4)} dollars, ${(modelSeconds(tokens) + ACTION_SECONDS).toFixed(2)} s`);
}

// Errors compound: a step needs the right target (grounding) and the right decision, assumed independent.
const grounding = 0.9, decision = 0.97;
const step = grounding * decision;
console.log(`per-step success ${step.toFixed(3)} (grounding ${grounding} x decision ${decision})`);
for (const n of [5, 10, 20]) {
  console.log(`  ${n} steps: task success ${(step ** n).toFixed(3)}`);
}
const tokens10 = 1500 * 10;
console.log(`10 steps with screenshots: ${tokens10} tokens, ${(tokens10 * PRICE_PER_MILLION / 1e6).toFixed(3)} dollars, ${(10 * (modelSeconds(1500) + ACTION_SECONDS)).toFixed(1)} s`);
