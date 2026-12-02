// Chunking with overlap, reciprocal rank fusion and re-ranking cost, on fixed numbers so that the output is the same every run.
// Number of chunks and total stored tokens when each chunk repeats `overlap` tokens of the previous one.
function chunkStats(length, size, overlap) {
  const stride = size - overlap;
  const count = length <= size ? 1 : Math.ceil((length - size) / stride) + 1;
  const lastStart = (count - 1) * stride;
  const stored = (count - 1) * size + (length - lastStart);
  return [count, stored];
}

for (const [size, overlap] of [[200, 50], [200, 0], [400, 50]]) {
  const [count, stored] = chunkStats(2000, size, overlap);
  console.log(`2000 tokens, chunk ${size}, overlap ${overlap}: ${count} chunks, ${stored} tokens stored (${((100 * (stored - 2000)) / 2000).toFixed(1)}% extra)`);
}

function reciprocalRankFusion(rankings, k = 60) {
  const scores = new Map();
  for (const ranking of rankings) {
    ranking.forEach((doc, i) => scores.set(doc, (scores.get(doc) ?? 0) + 1 / (k + i + 1)));
  }
  return [...scores.entries()].sort((a, b) => b[1] - a[1]);
}

const keywordList = ["d1", "d2", "d3"];
const embeddingList = ["d3", "d1", "d4"];
console.log("fused: " + reciprocalRankFusion([keywordList, embeddingList]).map(([doc, score]) => `${doc} ${score.toFixed(4)}`).join(", "));

const CANDIDATES = 100, MS_PER_PAIR = 5;
console.log(`re-ranking ${CANDIDATES} candidates one after another: ${CANDIDATES * MS_PER_PAIR} ms`);
