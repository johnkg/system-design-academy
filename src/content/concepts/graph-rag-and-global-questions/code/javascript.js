// Chunk count, indexing calls and the cost of one global question, on fixed numbers so that the output is the same every run.
function chunkCount(tokens, size, overlap) {
  const stride = size - overlap;
  return tokens <= size ? 1 : Math.ceil((tokens - size) / stride) + 1;
}

const CORPUS = 1000000, SIZE = 600, OVERLAP = 100;
const chunks = chunkCount(CORPUS, SIZE, OVERLAP);
console.log(`${CORPUS} tokens in chunks of ${SIZE} with overlap ${OVERLAP}: ${chunks} chunks, so at least ${chunks} extraction calls`);

const SUMMARIES = 320, SUMMARY_TOKENS = 500, PER_CALL = 16;
const mapCalls = Math.ceil(SUMMARIES / PER_CALL);
console.log(`global question: ${mapCalls} map calls + 1 reduce call = ${mapCalls + 1} calls, ${SUMMARIES * SUMMARY_TOKENS} tokens read`);

const TOP_K = 5;
console.log(`vector RAG question: 1 call, ${TOP_K * SIZE} tokens read`);

for (const overlap of [0, 100, 200]) {
  console.log(`overlap ${overlap}: ${chunkCount(CORPUS, SIZE, overlap)} chunks`);
}
