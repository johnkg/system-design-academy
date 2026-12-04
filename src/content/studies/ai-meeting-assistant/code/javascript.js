// An AI meeting assistant in miniature, in JavaScript: naming speakers, checking action item quotes, a map-reduce plan
// with its cost and missed decisions, a cost per meeting hour, and a retention sweep.
// Every number is an illustration, not a measurement. Money is in millionths of a dollar so the arithmetic stays exact.
const T = 12000, P = 300, E = 100, F = 600; // transcript tokens (one hour), prompt per call, decisions and items per chunk, final output
const D = 12, W = 400; // decisions in the hour, tokens of discussion behind one decision
const PRICE_IN = 3, PRICE_OUT = 15; // millionths of a dollar per token

const WORDS = [[0, "we"], [400, "ship"], [900, "friday"], [2100, "agreed"], [2600, "i"], [2800, "will"], [3000, "update"],
  [3300, "the"], [3500, "plan"], [5200, "i"], [5400, "will"], [5600, "send"], [5900, "the"], [6100, "budget"],
  [6400, "by"], [6600, "monday"]];
const TURNS = [[0, 2000, "S1"], [2000, 5000, "S2"], [5000, 8000, "S1"]]; // diarization: time ranges with anonymous labels
const NAMES = { S1: "Dana Reyes", S2: "Lee Park" }; // from the platform's active speaker events

function speakerAt(t) {
  for (const [start, end, label] of TURNS) {
    if (start <= t && t < end) return NAMES[label] ?? "Speaker ?";
  }
  return "Speaker ?";
}

function money(micro, places) {
  const scale = 10 ** (6 - places);
  return `$${Math.floor(micro / 1000000)}.${String(Math.floor((micro % 1000000) / scale)).padStart(places, "0")}`;
}

const tenths = (x) => `${Math.floor(x / 10)}.${x % 10}`;

// 1. Merge words with speaker ranges into named utterances.
const utterances = [];
for (const [t, word] of WORDS) {
  const who = speakerAt(t);
  const last = utterances[utterances.length - 1];
  if (last && last[0] === who) last[1].push(word);
  else utterances.push([who, [word]]);
}
for (const [who, words] of utterances) console.log(`${who}: ${words.join(" ")}`);

// 2. Keep an action item only if its quote appears in the transcript. The owner is the speaker of that quote.
const CANDIDATES = [["update the plan", "i will update the plan"], ["send the budget", "i will send the budget by monday"],
  ["book the venue", "i will book the venue"]];
let kept = 0;
for (const [task, quote] of CANDIDATES) {
  const hit = utterances.find(([, words]) => words.join(" ").includes(quote));
  if (hit) {
    kept += 1;
    console.log(`action item: ${task} | owner ${hit[0]} | quote "${quote}"`);
  } else {
    console.log(`rejected, quote not in transcript: ${task}`);
  }
}
console.log(`${CANDIDATES.length} candidates, ${kept} kept, ${CANDIDATES.length - kept} rejected`);

// 3. Map-reduce plan for the hour: calls, tokens, cost and expected missed decisions (in tenths of a decision).
function plan(chunk, overlap) {
  const n = Math.ceil(T / chunk);
  const size = Math.ceil(T / n);
  let tin, tout, calls;
  if (n === 1) {
    [tin, tout, calls] = [T + P, F, 1];
  } else {
    const mapIn = T + (n - 1) * overlap + n * P;
    const mapOut = n * (Math.floor(size / 10) + E);
    [tin, tout, calls] = [mapIn + mapOut + P, mapOut + F, n + 1];
  }
  const cost = tin * PRICE_IN + tout * PRICE_OUT;
  const longChunks = Math.floor((D * size * 25) / 100000); // a long chunk makes the model miss 2.5% of its decisions per 1,000 tokens
  const cut = Math.floor(((n - 1) * Math.max(0, W - overlap) * D * 10) / T); // decisions cut at a boundary that the overlap does not cover
  const context = n - 1; // 0.1 decision lost per boundary to context from another chunk
  return [calls, tin, tout, cost, longChunks + cut + context];
}

for (const [chunk, overlap] of [[1000, 200], [3000, 200], [12000, 200], [2000, 400]]) {
  const [calls, tin, tout, cost, missed] = plan(chunk, overlap);
  console.log(`chunks of ${chunk} tokens, overlap ${overlap}: ${calls} calls, ${tin} in, ${tout} out, ${money(cost, 4)}, ${tenths(missed)} of ${D} decisions missed`);
}

// 4. Cost per meeting hour, with the summary cost from the plan above (chunks of 3000, overlap 200).
const summary = plan(3000, 200)[3];
const parts = [["speech to text", 600000], ["speaker labels", 150000], ["capture", 200000], ["storage and index", 30000], ["summaries", summary]];
const total = parts.reduce((sum, [, v]) => sum + v, 0);
const share = Math.floor((summary * 1000 + Math.floor(total / 2)) / total);
console.log("cost per meeting hour: " + parts.map(([name, v]) => `${name} ${money(v, 3)}`).join(", ") + `, total ${money(total, 3)} (summaries ${tenths(share)}%)`);

// 5. Retention sweep: delete meetings older than the organization's limit unless a legal hold applies.
const RETENTION_DAYS = 90;
const MEETINGS = [[3, false], [45, false], [100, false], [200, true], [400, false]]; // [age in days, legal hold]
const keep = MEETINGS.filter(([age, hold]) => age <= RETENTION_DAYS || hold);
console.log(`retention ${RETENTION_DAYS} days, ${MEETINGS.filter(([, hold]) => hold).length} legal hold: kept ${keep.length}, deleted ${MEETINGS.length - keep.length}`);

// 6. May capture start?
function captureState(allowed, notice, objections) {
  if (!allowed) return "do not capture";
  if (!notice) return "wait until the notice is shown";
  return objections ? "stop capture, apply the organization's rule" : "capture";
}

for (const [allowed, notice, objections] of [[true, true, 0], [true, true, 1], [true, false, 0], [false, true, 0]]) {
  console.log(`policy ${allowed ? "allows" : "blocks"}, notice ${notice ? "shown" : "missing"}, ${objections} objections: ${captureState(allowed, notice, objections)}`);
}
