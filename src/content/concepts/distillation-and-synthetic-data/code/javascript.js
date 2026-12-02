// Soft targets with a temperature, the distillation loss and a filtering funnel, on fixed numbers so that the output is the same every run.
function softmax(logits, temperature = 1.0) {
  const exps = logits.map((z) => Math.exp(z / temperature));
  const total = exps.reduce((a, b) => a + b, 0);
  return exps.map((e) => e / total);
}

const TEACHER = [5.0, 2.0, -1.0];
const STUDENT = [3.0, 2.0, 0.0];
const T = 4.0;

for (const temp of [1.0, T]) {
  console.log(`teacher at T=${temp.toFixed(0)}: ` + softmax(TEACHER, temp).map((p) => p.toFixed(3)).join(", "));
}

const softT = softmax(TEACHER, T), softS = softmax(STUDENT, T);
const kl = softT.reduce((acc, t, i) => acc + t * Math.log(t / softS[i]), 0);
const hard = -Math.log(softmax(STUDENT, 1.0)[0]); // the true label is class 0
const ALPHA = 0.5;
const total = ALPHA * T * T * kl + (1 - ALPHA) * hard;
console.log(`soft loss (KL at T=${T.toFixed(0)}) ${kl.toFixed(3)}, scaled by T squared = ${T * T}: ${(T * T * kl).toFixed(3)}`);
console.log(`hard loss ${hard.toFixed(3)}, combined with alpha ${ALPHA}: ${total.toFixed(3)}`);

// Filtering generated examples (illustrative rates).
const generated = 1000;
const afterDuplicates = generated - Math.floor((generated * 15) / 100);
const afterInvalid = afterDuplicates - Math.floor((afterDuplicates * 10) / 100);
console.log(`generated ${generated}, after duplicates ${afterDuplicates}, after invalid ${afterInvalid}`);

// Weights in 16 bits take 2 bytes per parameter.
for (const [name, billions] of [["teacher", 70], ["student", 7]]) {
  console.log(`${name}: ${billions}B parameters, ${2 * billions} GB of weights`);
}
