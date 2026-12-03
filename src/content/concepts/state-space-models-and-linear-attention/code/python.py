# Memory and cost of attention versus a fixed recurrent state in a toy model, plus a tiny linear-attention state. Fixed numbers, same output every run.
LAYERS, KV_HEADS, HEAD_DIM, BYTES = 32, 8, 128, 2
Q_HEADS = 32
STATE_VALUES_PER_LAYER = 131072  # assumed: 4096 channels x expansion 2 x state size 16
N = 32768

kv_per_token = 2 * LAYERS * KV_HEADS * HEAD_DIM * BYTES
kv_total = kv_per_token * N
state_bytes = LAYERS * STATE_VALUES_PER_LAYER * BYTES
print(f"KV cache per token: {kv_per_token} bytes")
print(f"KV cache at {N} tokens: {kv_total / 2**30:.1f} GiB")
print(f"fixed state: {state_bytes} bytes = {state_bytes / 2**20:.1f} MiB")
print(f"cache equals state at {state_bytes // kv_per_token} tokens")

# Sequence mixing work for one generated token: 4 FLOPs per key per head dimension, against 4 FLOPs per state value.
attention_flops = 4 * Q_HEADS * HEAD_DIM * N * LAYERS
state_flops = 4 * STATE_VALUES_PER_LAYER * LAYERS
print(f"mixing work per token: attention {attention_flops}, state {state_flops}, ratio {attention_flops / state_flops:.1f}x")

# Exact recall bound: 15 bits per arbitrary token (vocabulary 32768), 1 percent of state bits usable.
usable_bits = state_bytes * 8 * 1 // 100
print(f"exact recall bound: {usable_bits // 15} tokens")

# A 2 dimensional linear-attention state S = sum of key * value.
def store(pairs):
    s = [0.0, 0.0]
    for k, v in pairs:
        s[0] += k[0] * v
        s[1] += k[1] * v
    return s

def read(s, q):
    return q[0] * s[0] + q[1] * s[1]

keys = [(1.0, 0.0), (0.0, 1.0), (0.6, 0.8)]
values = [1.0, 2.0, 3.0]
for count in (2, 3):
    s = store(list(zip(keys[:count], values[:count])))
    reads = ", ".join(f"{read(s, q):.1f}" for q in keys[:count])
    print(f"{count} pairs stored, reads: {reads}")
