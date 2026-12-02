// Exact attention for one query, computed block by block with a running softmax, on fixed numbers.
const SCORES = [1.0, 0.5, 2.0, -1.0, 3.0, 0.1]; // scores of one query against 6 positions
const VALUES = [1.0, 2.0, 3.0, 4.0, 5.0, 6.0]; // one number of value per position, to keep the example small
const BLOCK = 2;

// Standard attention: the softmax over the whole row at once.
const biggest = Math.max(...SCORES);
const exps = SCORES.map((s) => Math.exp(s - biggest));
const standard = exps.reduce((a, e, i) => a + e * VALUES[i], 0) / exps.reduce((a, e) => a + e, 0);
console.log(`standard attention output: ${standard.toFixed(3)}`);

// Block by block: keep a running maximum, a running sum and a running weighted output.
let runningMax = -Infinity, runningSum = 0, runningOut = 0;
for (let start = 0; start < SCORES.length; start += BLOCK) {
  const block = SCORES.slice(start, start + BLOCK), values = VALUES.slice(start, start + BLOCK);
  const newMax = Math.max(runningMax, ...block);
  const scale = runningMax === -Infinity ? 0 : Math.exp(runningMax - newMax); // shrink what we had
  runningSum = runningSum * scale + block.reduce((a, s) => a + Math.exp(s - newMax), 0);
  runningOut = runningOut * scale + block.reduce((a, s, i) => a + Math.exp(s - newMax) * values[i], 0);
  runningMax = newMax;
  console.log(`block ${start / BLOCK + 1}: max ${runningMax.toFixed(1)}, scale ${scale.toFixed(3)}, sum ${runningSum.toFixed(3)}, output so far ${(runningOut / runningSum).toFixed(3)}`);
}

const tiled = runningOut / runningSum;
console.log(`block by block output: ${tiled.toFixed(3)}`);
console.log(`same as standard: ${Math.abs(tiled - standard) < 1e-9 ? "True" : "False"}`);
