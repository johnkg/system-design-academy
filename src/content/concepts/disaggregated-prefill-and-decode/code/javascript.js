// A toy model of colocated against split prefill and decode serving. All constants are illustrative, not measurements.
const PREFILL_TOKENS_PER_S = 10000.0; // compute-bound prefill speed of one GPU
const STEP_MS = 25.0;                 // one decode step, memory-bandwidth-bound, for a batch
const BATCH = 16.0;                   // requests sharing a decode step
const KV_MB_PER_TOKEN = 0.8;          // KV cache size per prompt token
const LINK_GB_PER_S = 25.0;           // assumed link between prefill and decode GPUs

function model(prompt, out, gpus, sloMs) {
  const prefillMs = prompt / PREFILL_TOKENS_PER_S * 1000;
  const transferMs = prompt * KV_MB_PER_TOKEN / LINK_GB_PER_S;
  const coloTtft = prefillMs + STEP_MS / 2;
  const splitTtft = prefillMs + transferMs;
  const capacity = 1 / (prefillMs / 1000 + out * STEP_MS / 1000 / BATCH);
  const sloLimit = (1 - STEP_MS / sloMs) / (prefillMs / 1000);
  const coloGpu = Math.min(capacity, sloLimit);
  const prefillCap = 1000 / prefillMs;
  const decodeCap = BATCH * 1000 / (out * STEP_MS);
  let best = -1.0, bestP = 1;
  for (let p = 1; p < gpus; p++) {
    const v = Math.min(p * prefillCap, (gpus - p) * decodeCap);
    if (v > best + 1e-9) { best = v; bestP = p; }
  }
  return [prefillMs, transferMs, coloTtft, splitTtft, capacity, coloGpu, best, bestP];
}

for (const slo of [30.0, 40.0]) {
  const [pre, tr, ct, st, cap, cg, splitTotal, p] = model(512, 64, 8, slo);
  console.log(`TPOT target ${slo.toFixed(0)} ms, 512 prompt tokens, 64 output tokens, 8 GPUs`);
  console.log(`  prefill ${pre.toFixed(1)} ms, KV transfer ${tr.toFixed(1)} ms, TTFT colocated ${ct.toFixed(1)} ms, split ${st.toFixed(1)} ms`);
  console.log(`  colocated goodput ${cg.toFixed(2)} per GPU, ${(cg * 8).toFixed(1)} total, split ${p} prefill + ${8 - p} decode GPUs, ${splitTotal.toFixed(1)} total`);
}

// Colocated TPOT at full load: decode steps lose the share of time spent on prefill.
{
  const [pre, , , , cap] = model(512, 64, 8, 30.0);
  console.log(`colocated TPOT at full load ${(STEP_MS / (1 - cap * pre / 1000)).toFixed(1)} ms against ${STEP_MS.toFixed(1)} ms split`);
}

// Figures from the DistServe paper: per-GPU rates 5.6 (prefill only) and 10 (decode only), colocated 1.6.
const system = Math.min(2 * 5.6, 1 * 10.0);
console.log(`2 prefill + 1 decode GPUs serve ${system.toFixed(1)} req/s, ${(system / 3).toFixed(2)} per GPU, ${(system / 3 / 1.6).toFixed(1)}x the colocated 1.6`);

// KV cache of one 512 token request on OPT-66B is about 1.13 GB (DistServe); at 10 requests per second:
const gbPerS = 1.13 * 10;
console.log(`${gbPerS.toFixed(1)} GB per second, ${(gbPerS * 8).toFixed(1)} Gbps`);
