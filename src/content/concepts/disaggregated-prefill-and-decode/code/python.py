# A toy model of colocated against split prefill and decode serving. All constants are illustrative, not measurements.
PREFILL_TOKENS_PER_S = 10000.0  # compute-bound prefill speed of one GPU
STEP_MS = 25.0                  # one decode step, memory-bandwidth-bound, for a batch
BATCH = 16.0                    # requests sharing a decode step
KV_MB_PER_TOKEN = 0.8           # KV cache size per prompt token
LINK_GB_PER_S = 25.0            # assumed link between prefill and decode GPUs


def model(prompt, out, gpus, slo_ms):
    prefill_ms = prompt / PREFILL_TOKENS_PER_S * 1000
    transfer_ms = prompt * KV_MB_PER_TOKEN / LINK_GB_PER_S
    colo_ttft = prefill_ms + STEP_MS / 2
    split_ttft = prefill_ms + transfer_ms
    capacity = 1 / (prefill_ms / 1000 + out * STEP_MS / 1000 / BATCH)
    slo_limit = (1 - STEP_MS / slo_ms) / (prefill_ms / 1000)
    colo_gpu = min(capacity, slo_limit)
    prefill_cap = 1000 / prefill_ms
    decode_cap = BATCH * 1000 / (out * STEP_MS)
    best, best_p = -1.0, 1
    for p in range(1, gpus):
        v = min(p * prefill_cap, (gpus - p) * decode_cap)
        if v > best + 1e-9:
            best, best_p = v, p
    return prefill_ms, transfer_ms, colo_ttft, split_ttft, capacity, colo_gpu, best, best_p


for slo in (30.0, 40.0):
    pre, tr, ct, st, cap, cg, split_total, p = model(512, 64, 8, slo)
    print(f"TPOT target {slo:.0f} ms, 512 prompt tokens, 64 output tokens, 8 GPUs")
    print(f"  prefill {pre:.1f} ms, KV transfer {tr:.1f} ms, TTFT colocated {ct:.1f} ms, split {st:.1f} ms")
    print(f"  colocated goodput {cg:.2f} per GPU, {cg * 8:.1f} total, split {p} prefill + {8 - p} decode GPUs, {split_total:.1f} total")

# Colocated TPOT at full load: decode steps lose the share of time spent on prefill.
pre, tr, ct, st, cap, cg, split_total, p = model(512, 64, 8, 30.0)
print(f"colocated TPOT at full load {STEP_MS / (1 - cap * pre / 1000):.1f} ms against {STEP_MS:.1f} ms split")

# Figures from the DistServe paper: per-GPU rates 5.6 (prefill only) and 10 (decode only), colocated 1.6.
system = min(2 * 5.6, 1 * 10.0)
print(f"2 prefill + 1 decode GPUs serve {system:.1f} req/s, {system / 3:.2f} per GPU, {system / 3 / 1.6:.1f}x the colocated 1.6")

# KV cache of one 512 token request on OPT-66B is about 1.13 GB (DistServe); at 10 requests per second:
gb_per_s = 1.13 * 10
print(f"{gb_per_s:.1f} GB per second, {gb_per_s * 8:.1f} Gbps")
