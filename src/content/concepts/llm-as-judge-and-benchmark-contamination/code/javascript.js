// Win-rate interval, contamination inflation and pass^k, on fixed numbers so that the output is the same every run.
function winRateInterval(wins, n) {
  const p = wins / n;
  const half = 1.96 * Math.sqrt((p * (1 - p)) / n);
  return [p - half, p + half];
}

for (const [wins, n] of [[60, 100], [240, 400]]) {
  const [low, high] = winRateInterval(wins, n);
  console.log(`win rate ${wins}/${n}: 95% interval ${(100 * low).toFixed(1)} to ${(100 * high).toFixed(1)} percent`);
}

const reportedScore = (trueSkill, leaked) => (1 - leaked) * trueSkill + leaked;

for (const leaked of [0.0, 0.2, 0.5]) {
  console.log(`true skill 0.60, leaked ${leaked.toFixed(1)}: reported ${reportedScore(0.60, leaked).toFixed(2)}`);
}

for (const k of [1, 4, 8]) {
  console.log(`success 0.90 per run, pass^${k}: ${(0.90 ** k).toFixed(3)}`);
}
