// A first-token latency budget for three retrieval designs, and a citation check with a threshold, in JavaScript.
// All times are milliseconds. The numbers are an example budget, not measurements.
const REWRITE = 150, INDEX = 120, FETCH = 400, RERANK = 80, FIRST_TOKEN = 350;
const BUDGET = 1000;

// search the index, then fetch pages, one after the other
const sequential = () => REWRITE + INDEX + FETCH + RERANK + FIRST_TOKEN;

// index and live fetch run together, the answer waits for the slower one
const parallel = () => REWRITE + Math.max(INDEX, FETCH) + RERANK + FIRST_TOKEN;

// start on the index results, and let the slow live page join the answer later
const streamed = () => REWRITE + INDEX + RERANK + FIRST_TOKEN;

function report(name, ms) {
  const verdict = `${Math.abs(ms - BUDGET)} ms ${ms > BUDGET ? 'over' : 'under'} the ${BUDGET} ms budget`;
  console.log(`${name}: first token after ${ms} ms, ${verdict}`);
}

report('sequential retrieval', sequential());
report('parallel retrieval', parallel());
report('stream, slow page joins late', streamed());

// Citation check: the share of a claim's terms that appear in the passage it cites (a toy stand-in for a verifier model).
const PASSAGES = {
  1: 'eiffel tower 330 metres tall completed 1889 paris',
  2: 'tower repainted every seven years 60 tonnes paint',
};
const CLAIMS = [
  ['eiffel tower 330 metres tall', 1],
  ['completed 1889', 1],
  ['painted twenty tonnes', 2],
  ['tower repainted seven paris', 2],
];

function support(claim, passageId) {
  const words = new Set(PASSAGES[passageId].split(' '));
  const terms = claim.split(' ');
  return Math.floor((100 * terms.filter((t) => words.has(t)).length) / terms.length);
}

const scores = CLAIMS.map(([text, id]) => support(text, id));
scores.forEach((score, i) => {
  console.log(`claim ${i + 1} cites [${CLAIMS[i][1]}]: ${score} percent of its terms are in the passage`);
});

for (const threshold of [60, 80]) {
  const dropped = [];
  scores.forEach((score, i) => { if (score < threshold) dropped.push(String(i + 1)); });
  console.log(`threshold ${threshold}: kept ${CLAIMS.length - dropped.length} of ${CLAIMS.length} claims, dropped claims: ${dropped.join(', ')}`);
}
