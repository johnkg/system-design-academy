// Quality attributes and trade-off analysis: weighted scoring of three candidate designs. All numbers are toy examples.
// Look for: the winner changes when the weights change, and in the "Even" weights it flips after only 4 points move from cost to modifiability.
const ATTRIBUTES = ["latency", "availability", "modifiability", "cost", "security", "operability"];
// Scores 1 to 10, higher is better for the user of the design (so a high cost score means cheap).
const DESIGNS = [
  ["Single deployable", [8, 4, 5, 9, 6, 9]],
  ["Services and events", [5, 9, 9, 3, 6, 4]],
  ["Replicated and cached", [9, 8, 5, 5, 7, 6]],
];
// Weights are whole points that add up to 100.
const SCENARIOS = [
  ["Flash sale", [35, 30, 5, 10, 10, 10]],
  ["Lean startup", [10, 10, 15, 35, 10, 20]],
  ["Fast-changing product", [5, 15, 45, 5, 10, 20]],
  ["Even", [17, 17, 17, 17, 16, 16]],
];

// Totals stay in whole numbers (score times points) and are divided by 100 only when printed.
function totals(weights) {
  return DESIGNS.map(([, scores]) => scores.reduce((sum, s, i) => sum + s * weights[i], 0));
}
function rank(weights) {
  const t = totals(weights);
  const order = t.map((_, i) => i).sort((a, b) => t[b] - t[a]);
  return { t, winner: DESIGNS[order[0]][0], margin: (t[order[0]] - t[order[1]]) / 100 };
}
const show = (n) => (n / 100).toFixed(3);

for (const [name, weights] of SCENARIOS) {
  const { t, winner, margin } = rank(weights);
  const cells = DESIGNS.map(([d], i) => `${d} ${show(t[i])}`).join(" | ");
  console.log(`${name}: ${cells} | winner ${winner} by ${margin.toFixed(3)}`);
}

// Sensitivity: take the "Even" weights and move k points from cost to modifiability.
const even = SCENARIOS[3][1];
let first = -1;
const base = rank(even).winner;
for (let k = 0; k <= 6; k++) {
  const w = even.slice();
  w[3] -= k;
  w[2] += k;
  const { t, winner, margin } = rank(w);
  if (first < 0 && winner !== base) first = k;
  console.log(`Even, move ${k} points from cost to modifiability: ${DESIGNS.map(([d], i) => `${d} ${show(t[i])}`).join(" | ")} | winner ${winner} by ${margin.toFixed(3)}`);
}
console.log(`Winner changes from ${base} after ${first} points.`);
