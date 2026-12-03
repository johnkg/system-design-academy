// Memory and cost of attention versus a fixed recurrent state in a toy model, plus a tiny linear-attention state. Fixed numbers, same output every run.
const LAYERS = 32, KV_HEADS = 8, HEAD_DIM = 128, BYTES = 2;
const Q_HEADS = 32;
const STATE_VALUES_PER_LAYER = 131072; // assumed: 4096 channels x expansion 2 x state size 16
const N = 32768;

const kvPerToken = 2 * LAYERS * KV_HEADS * HEAD_DIM * BYTES;
const kvTotal = kvPerToken * N;
const stateBytes = LAYERS * STATE_VALUES_PER_LAYER * BYTES;
console.log(`KV cache per token: ${kvPerToken} bytes`);
console.log(`KV cache at ${N} tokens: ${(kvTotal / 2 ** 30).toFixed(1)} GiB`);
console.log(`fixed state: ${stateBytes} bytes = ${(stateBytes / 2 ** 20).toFixed(1)} MiB`);
console.log(`cache equals state at ${Math.floor(stateBytes / kvPerToken)} tokens`);

// Sequence mixing work for one generated token: 4 FLOPs per key per head dimension, against 4 FLOPs per state value.
const attentionFlops = 4 * Q_HEADS * HEAD_DIM * N * LAYERS;
const stateFlops = 4 * STATE_VALUES_PER_LAYER * LAYERS;
console.log(`mixing work per token: attention ${attentionFlops}, state ${stateFlops}, ratio ${(attentionFlops / stateFlops).toFixed(1)}x`);

// Exact recall bound: 15 bits per arbitrary token (vocabulary 32768), 1 percent of state bits usable.
const usableBits = Math.floor((stateBytes * 8 * 1) / 100);
console.log(`exact recall bound: ${Math.floor(usableBits / 15)} tokens`);

// A 2 dimensional linear-attention state S = sum of key * value.
function store(pairs) {
  const s = [0.0, 0.0];
  for (const [k, v] of pairs) {
    s[0] += k[0] * v;
    s[1] += k[1] * v;
  }
  return s;
}

function read(s, q) {
  return q[0] * s[0] + q[1] * s[1];
}

const keys = [[1.0, 0.0], [0.0, 1.0], [0.6, 0.8]];
const values = [1.0, 2.0, 3.0];
for (const count of [2, 3]) {
  const s = store(keys.slice(0, count).map((k, i) => [k, values[i]]));
  const reads = keys.slice(0, count).map((q) => read(s, q).toFixed(1)).join(", ");
  console.log(`${count} pairs stored, reads: ${reads}`);
}
