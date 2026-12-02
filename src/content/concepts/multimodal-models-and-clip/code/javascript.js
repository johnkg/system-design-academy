// Image patches and a CLIP-style matching loss, on fixed numbers so that the output is the same every run.
const SIDE = 224, PATCH = 16;
const patches = Math.floor(SIDE / PATCH) ** 2;
const positions = patches + 1; // plus the learnable class token
console.log(`${SIDE} x ${SIDE} image with ${PATCH} x ${PATCH} patches: ${patches} patches, ${positions} positions`);
console.log(`attention scores per head per layer: ${positions * positions}`);

// Similarity of each image (row) with each caption (column); the right pairs are on the diagonal.
const SIMILARITY = [[0.9, 0.2, 0.1], [0.1, 0.8, 0.3], [0.2, 0.1, 0.7]];
const TEMPERATURE = 0.5;

function softmax(values) {
  const exps = values.map((v) => Math.exp(v / TEMPERATURE));
  const total = exps.reduce((a, b) => a + b, 0);
  return exps.map((e) => e / total);
}

const n = SIMILARITY.length;
const byImage = SIMILARITY.map((row) => softmax(row)); // which caption belongs to this image
const byCaption = SIMILARITY.map((_, j) => softmax(SIMILARITY.map((row) => row[j]))); // which image belongs to this caption
console.log("right caption for each image: " + byImage.map((row, i) => row[i].toFixed(3)).join(", "));
const imageLoss = -byImage.reduce((a, row, i) => a + Math.log(row[i]), 0) / n;
const captionLoss = -byCaption.reduce((a, col, j) => a + Math.log(col[j]), 0) / n;
console.log(`loss: image to caption ${imageLoss.toFixed(3)}, caption to image ${captionLoss.toFixed(3)}, average ${((imageLoss + captionLoss) / 2).toFixed(3)}`);

// Zero-shot classification: the class whose text vector is closest to the image vector wins.
const CLASSES = ["dog", "cat", "car"];
const probs = softmax([0.8, 0.3, 0.1]);
let best = 0;
probs.forEach((p, i) => { if (p > probs[best]) best = i; });
console.log("zero-shot: " + CLASSES.map((c, i) => `${c} ${probs[i].toFixed(3)}`).join(", ") + ` -> ${CLASSES[best]}`);
