// A document funnel with cost per token, MinHash banding odds and a lineage lookup, in JavaScript.
// The keep rates and costs are an example, not measurements. Everything is integer arithmetic or rounded to thousandths,
// so every language prints the same numbers.
const START_DOCS = 10000000, TOKENS_PER_DOC = 800;
const STAGES = [ // name, percent kept, dollars per million documents entering the stage
  ["extract text", 80, 40],
  ["language and quality", 40, 15],
  ["PII, license and exclusions", 90, 20],
  ["exact duplicates", 75, 3],
  ["near duplicates", 70, 50],
  ["decontamination", 99, 6],
];
const n = (x) => x.toLocaleString("en-US");

let docs = START_DOCS, totalMicro = 0;
console.log(`documents in: ${n(docs)}`);
for (const [name, keep, cost] of STAGES) {
  const micro = docs * cost; // millionths of a dollar
  totalMicro += micro;
  docs = Math.floor((docs * keep) / 100);
  console.log(`${name}: keeps ${keep}%, ${n(docs)} documents left, cost $${n(Math.floor(micro / 1000000))}`);
}
const tokens = docs * TOKENS_PER_DOC;
console.log(`output: ${n(docs)} documents, ${n(tokens)} tokens, total cost $${n(Math.floor(totalMicro / 1000000))}`);
console.log(`cost per billion tokens: $${n(Math.floor((totalMicro * 1000) / tokens))}`);
console.log(`near-duplicate stage run first on every document: $${n(Math.floor((START_DOCS * 50) / 1000000))}`);

// MinHash LSH: a pair is compared only if all rows of at least one band match.
const candidateOdds = (s, bands, rows) => 1 - Math.pow(1 - Math.pow(s, rows), bands);

for (const [bands, rows] of [[16, 8], [32, 4]]) {
  const cells = [];
  for (const k of [50, 60, 70, 80, 90]) {
    const v = Math.floor(candidateOdds(k / 100, bands, rows) * 1000 + 0.5);
    cells.push(`${(k / 100).toFixed(1)} -> ${Math.floor(v / 1000)}.${String(v % 1000).padStart(3, "0")}`);
  }
  console.log(`${bands} bands x ${rows} rows (${bands * rows} hashes), chance a pair becomes a candidate: ${cells.join(", ")}`);
}

// Dataset version id: a hash of the exact inputs and settings.
function fnv1a(text) {
  let h = 0x811c9dc5;
  for (let i = 0; i < text.length; i++) {
    h ^= text.charCodeAt(i);
    h = Math.imul(h, 0x01000193) >>> 0;
  }
  return h.toString(16).padStart(8, "0");
}

console.log("dataset version id:", fnv1a("snapshot=2026-03;minhash=16x8;exclude=v12;decon=v4"));
console.log("same settings again:", fnv1a("snapshot=2026-03;minhash=16x8;exclude=v12;decon=v4"));
console.log("exclusion list v13:", fnv1a("snapshot=2026-03;minhash=16x8;exclude=v13;decon=v4"));

// Lineage: which dataset versions contain a shard, and which models were trained on them.
const VERSIONS = { v1: ["s0", "s1", "s2", "s3"], v2: ["s0", "s1", "s3", "s4"], v3: ["s0", "s1", "s4", "s5"] };
const MODELS = [["base-1", "v1"], ["base-2", "v2"], ["chat-2", "v3"]];
for (const shard of ["s2", "s4"]) {
  const found = Object.keys(VERSIONS).filter((v) => VERSIONS[v].includes(shard));
  const trained = MODELS.filter(([, v]) => found.includes(v)).map(([m]) => m);
  console.log(`takedown hits shard ${shard}: in ${found.join(", ")}; models: ${trained.join(", ")}`);
}
