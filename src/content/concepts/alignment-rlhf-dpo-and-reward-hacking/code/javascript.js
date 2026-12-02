// Preference tuning in numbers: a Bradley-Terry preference, the DPO loss, and best-of-n against a flawed reward.
const sigmoid = (x) => 1 / (1 + Math.exp(-x));

const rewardA = 1.2, rewardB = 0.4;
console.log(`chance A is preferred to B: ${sigmoid(rewardA - rewardB).toFixed(3)}`);
console.log(`chance B is preferred to A: ${sigmoid(rewardB - rewardA).toFixed(3)}`);

// -log sigmoid(beta * ((policy - reference) on the chosen answer minus the same on the rejected one)).
function dpoLoss(policyChosen, policyRejected, refChosen, refRejected, beta) {
  const margin = beta * ((policyChosen - refChosen) - (policyRejected - refRejected));
  return [margin, -Math.log(sigmoid(margin))];
}

// Log-probabilities of the chosen and the rejected answer under the tuned model and under the frozen reference.
const [startMargin, startLoss] = dpoLoss(-11.0, -11.5, -11.0, -11.5, 0.1);
const [margin, loss] = dpoLoss(-10.0, -12.0, -11.0, -11.5, 0.1);
console.log(`DPO at the start: margin ${startMargin.toFixed(2)}, loss ${startLoss.toFixed(3)}`);
console.log(`DPO after tuning: margin ${margin.toFixed(2)}, loss ${loss.toFixed(3)}`);

// Best-of-n against a proxy reward that also pays for padding. Each candidate is [true quality, padding].
const CANDIDATES = [[0.6, 0.0], [0.7, 0.0], [0.5, 0.4], [0.8, 0.0], [0.4, 0.8], [0.9, 0.0], [0.3, 1.0], [0.95, 0.0]];
for (const n of [1, 2, 4, 8]) {
  const pool = CANDIDATES.slice(0, n);
  let best = pool[0];
  for (const c of pool) if (c[0] + c[1] > best[0] + best[1]) best = c; // the candidate with the highest proxy reward
  console.log(`best of ${n}: proxy reward ${(best[0] + best[1]).toFixed(2)}, true quality ${best[0].toFixed(2)}`);
}
