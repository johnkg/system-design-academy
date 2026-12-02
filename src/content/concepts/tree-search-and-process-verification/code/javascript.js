// Success of a single chain and of a step-by-step search, on fixed numbers so that the output is the same every run.
const P_STEP = 0.7; // chance that one proposed candidate is correct
const STEPS = 4;
const EVALUATIONS = 3; // evaluation samples per candidate

const chain = (p, steps) => p ** steps;

// Each step proposes `breadth` candidates; the verifier picks a correct one, when there is one, with probability `reliability`.
function search(p, steps, breadth, reliability) {
  const someCorrect = 1 - (1 - p) ** breadth;
  const step = someCorrect * (breadth > 1 ? reliability : 1.0);
  return step ** steps;
}

const calls = (steps, breadth) => steps * breadth * (1 + EVALUATIONS);

console.log(`single chain of ${STEPS} steps: ${chain(P_STEP, STEPS).toFixed(3)}, 1 call`);
for (const [breadth, reliability] of [[1, 1.0], [3, 1.0], [5, 1.0], [5, 0.9], [5, 0.7]]) {
  console.log(`breadth ${breadth}, verifier ${reliability.toFixed(1)}: success ${search(P_STEP, STEPS, breadth, reliability).toFixed(3)}, ${calls(STEPS, breadth)} calls`);
}
