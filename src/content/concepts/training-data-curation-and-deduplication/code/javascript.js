// Toy near-duplicate detection (word 3-shingles, MinHash), the banding curve, and a token budget, on fixed inputs.
const DOCS = {
  A: "the quick brown fox jumps over the lazy dog near the river bank today",
  B: "the quick brown fox jumps over the lazy dog near the river bank tonight",
  C: "stock markets rallied on tuesday as investors weighed new inflation data",
};
const PRIME = 1009;
const NUM_HASHES = 128;

function shingles(text, n = 3) {
  const words = text.split(" ");
  const out = new Set();
  for (let i = 0; i + n <= words.length; i++) out.add(words.slice(i, i + n).join(" "));
  return out;
}

function jaccard(a, b) {
  let inter = 0;
  for (const x of a) if (b.has(x)) inter++;
  return inter / (a.size + b.size - inter);
}

const ids = new Map();
const sets = {};
for (const [name, text] of Object.entries(DOCS)) {
  sets[name] = shingles(text);
  for (const s of [...sets[name]].sort()) if (!ids.has(s)) ids.set(s, ids.size);
}

function signature(shingleSet) {
  const sig = [];
  for (let i = 0; i < NUM_HASHES; i++) {
    const a = 1 + ((37 * i) % (PRIME - 1));
    const b = (91 * i + 13) % PRIME;
    let low = Infinity;
    for (const s of shingleSet) low = Math.min(low, (a * ids.get(s) + b) % PRIME);
    sig.push(low);
  }
  return sig;
}

const sigs = {};
for (const name of Object.keys(sets)) sigs[name] = signature(sets[name]);
for (const [x, y] of [["A", "B"], ["A", "C"]]) {
  const exact = jaccard(sets[x], sets[y]);
  let same = 0;
  for (let i = 0; i < NUM_HASHES; i++) if (sigs[x][i] === sigs[y][i]) same++;
  console.log(`${x} vs ${y}: exact Jaccard ${exact.toFixed(3)}, MinHash estimate with ${NUM_HASHES} hashes ${(same / NUM_HASHES).toFixed(3)}`);
}

// Probability that a pair becomes a candidate: 1 - (1 - s^b)^r with r = 450 bands of b = 20 hashes each (Lee et al.'s notation; many textbooks swap the letters).
const B = 20, R = 450;
for (const s of [0.5, 0.7, 0.8, 0.9]) {
  const p = 1 - Math.pow(1 - Math.pow(s, B), R);
  console.log(`similarity ${s.toFixed(1)}: candidate probability ${(100 * p).toFixed(1)} percent`);
}

// Token budget (illustrative numbers): duplicated share of the crawl and the passes over unique text.
const raw = 1000, dupPercent = 7, budget = 1500;
const unique = Math.floor((raw * (100 - dupPercent)) / 100);
console.log(`crawl ${raw}B tokens, ${dupPercent} percent in repeats: ${unique}B unique`);
console.log(`budget ${budget}B tokens: ${(budget / raw).toFixed(2)} passes over raw, ${(budget / unique).toFixed(2)} passes over unique`);

// Mixture weights on The Pile for two domains (DoReMi paper, Table 1), applied to a 100B token budget.
const total = 100;
const weights = { "Pile-CC": [0.1121, 0.6057], ArXiv: [0.1052, 0.0036] };
for (const [name, [baseline, doremi]] of Object.entries(weights)) {
  console.log(`${name}: baseline ${(total * baseline).toFixed(1)}B tokens, DoReMi ${(total * doremi).toFixed(1)}B tokens`);
}
