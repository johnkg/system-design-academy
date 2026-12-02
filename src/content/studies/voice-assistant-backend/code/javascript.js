// A latency budget for three pipeline designs, and a reply that stops when the user interrupts, in JavaScript.
// All times are milliseconds. The numbers are an example budget, not measurements.
const SILENCE_WAIT = 500, NETWORK = 100; // wait before the end of speech is declared, and the round trip to the device
const BUDGET = 1200;

// recognise the whole recording, write the whole reply, synthesise all of it
const waitForEachStage = () => SILENCE_WAIT + 800 + 1800 + 1200 + NETWORK;

// final transcript, first model token, first audio chunk
const streamed = () => SILENCE_WAIT + 150 + 300 + 200 + NETWORK;

function earlyStart(hitPercent) {
  const hit = SILENCE_WAIT + 300 + 200 + NETWORK; // the partial transcript was already right
  const miss = streamed() + 300; // restart after the final transcript changed, 300 ms of work wasted
  return Math.floor((hitPercent * hit + (100 - hitPercent) * miss) / 100);
}

function report(name, ms) {
  const verdict = `${Math.abs(ms - BUDGET)} ms ${ms > BUDGET ? "over" : "under"} the ${BUDGET} ms budget`;
  console.log(`${name}: first audio after ${ms} ms, ${verdict}`);
}

report("wait for each stage", waitForEachStage());
report("stream between stages", streamed());
report("stream and start early (80% right)", earlyStart(80));

// Barge-in: the user speaks while the reply is playing, so the rest of the reply is cancelled.
const CHUNKS = 5, INTERRUPT_AFTER = 2;
const played = Math.min(INTERRUPT_AFTER, CHUNKS);
console.log(`reply of ${CHUNKS} chunks, user interrupts after chunk ${INTERRUPT_AFTER}: ${played} played, ${CHUNKS - played} cancelled`);
