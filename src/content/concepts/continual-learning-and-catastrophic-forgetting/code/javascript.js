// A two-task toy model with one shared weight, an EWC-style quadratic penalty, replay, and two small calculations, on fixed numbers.
// Task A wants the weight at 1, task B wants it at 3. Losses: A = (F / 2) * (w - 1)^2 with F = 2, B = (w - 3)^2.
const FISHER = 2.0;
const A_BEST = 1.0, B_BEST = 3.0;

const lossA = (w) => (FISHER / 2) * (w - A_BEST) ** 2;
const lossB = (w) => (w - B_BEST) ** 2;

function withPenalty(lam) {
  // Minimize lossB(w) + (lam / 2) * FISHER * (w - A_BEST)^2. Setting the derivative to zero gives:
  const c = (lam * FISHER) / 2;
  return (B_BEST + c * A_BEST) / (1 + c);
}

const w0 = A_BEST;
console.log(`after task A: w ${w0.toFixed(2)}, task A loss ${lossA(w0).toFixed(2)}, task B loss ${lossB(w0).toFixed(2)}`);
for (const lam of [0, 1, 10]) {
  const w = withPenalty(lam);
  console.log(`penalty ${lam}: w ${w.toFixed(2)}, task A loss ${lossA(w).toFixed(2)}, task B loss ${lossB(w).toFixed(2)}`);
}

// Replay: train on a mix, 25 percent task A and 75 percent task B. The mix is minimized at w = 3 - 2 * p.
const p = 0.25;
const wr = B_BEST - (B_BEST - A_BEST) * p;
console.log(`replay ${Math.floor(p * 100)} percent: w ${wr.toFixed(2)}, task A loss ${lossA(wr).toFixed(2)}, task B loss ${lossB(wr).toFixed(2)}`);

// A Fisher-style importance: the mean of squared per-example gradients of the loss for one weight.
const grads = [0.5, -1.5, 2.0, -1.0];
const fisher = grads.reduce((acc, g) => acc + g * g, 0) / grads.length;
console.log(`importance from squared gradients: ${fisher.toFixed(3)}`);

// LoRA parameter count for one 4096 by 4096 matrix at rank 16.
const d = 4096, k = 4096, r = 16;
const full = d * k, lora = d * r + r * k;
console.log(`full ${full}, LoRA ${lora}, share ${((100 * lora) / full).toFixed(2)} percent`);
