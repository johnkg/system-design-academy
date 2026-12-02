// The diffusion noise schedule and sampling cost, on fixed numbers so that the output is the same every run.
const T = 1000;
const BETAS = Array.from({ length: T }, (_, i) => 0.0001 + ((0.02 - 0.0001) * i) / (T - 1)); // linear schedule, as in the DDPM paper

let alphaBar = 1.0;
const signal = {};
BETAS.forEach((beta, i) => {
  const t = i + 1;
  alphaBar *= 1 - beta; // the share of the original image that is left after t steps
  if (t === 100 || t === 500 || t === 1000) signal[t] = alphaBar;
});
for (const [t, a] of Object.entries(signal)) {
  console.log(`step ${t}: image share ${Math.sqrt(a).toFixed(3)}, noise share ${Math.sqrt(1 - a).toFixed(3)}`);
}

const x0 = 0.8, noise = -0.5, t = 500;
const xt = Math.sqrt(signal[t]) * x0 + Math.sqrt(1 - signal[t]) * noise;
console.log(`x0 ${x0} with noise ${noise} at step ${t}: ${xt.toFixed(3)}`);

const predicted = -0.4;
console.log(`training loss for predicted noise ${predicted}: ${((noise - predicted) ** 2).toFixed(3)}`);

const MS_PER_CALL = 50;
for (const steps of [1000, 50]) {
  console.log(`${steps} steps: ${steps} network calls, ${((steps * MS_PER_CALL) / 1000).toFixed(1)} s per image`);
}
