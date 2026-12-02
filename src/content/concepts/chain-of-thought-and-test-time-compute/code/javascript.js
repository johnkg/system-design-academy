// Majority voting over sampled answers, on fixed numbers so that the output is the same every run.
// Five sampled chains of thought ended in these final answers.
const answers = ["42", "42", "41", "42", "40"];
const counts = new Map();
for (const a of answers) counts.set(a, (counts.get(a) ?? 0) + 1);
const ranked = [...counts.entries()].sort((a, b) => b[1] - a[1]);
const [winner, votes] = ranked[0];
const byAnswerDescending = [...counts.entries()].sort((a, b) => (a[0] < b[0] ? 1 : -1));
console.log(`votes: ${byAnswerDescending.map(([a, n]) => `${a} x${n}`).join(", ")}`);
console.log(`majority answer: ${winner} with ${votes} of ${answers.length} votes`);

function choose(n, r) {
  let result = 1;
  for (let i = 1; i <= r; i++) result = (result * (n - r + i)) / i;
  return Math.round(result);
}

// Chance that more than half of k independent samples are right, when there are two possible answers.
function majorityAccuracy(p, k) {
  let total = 0;
  for (let j = Math.floor(k / 2) + 1; j <= k; j++) total += choose(k, j) * p ** j * (1 - p) ** (k - j);
  return total;
}

for (const p of [0.6, 0.4]) {
  const row = [1, 3, 5, 9].map((k) => `${k} samples ${majorityAccuracy(p, k).toFixed(3)}`).join(", ");
  console.log(`each sample right with probability ${p}: ${row}`);
}

const TOKENS_PER_CHAIN = 300;
console.log(`cost of 5 chains: ${5 * TOKENS_PER_CHAIN} tokens, ${5}x one chain`);
