# Lock striping and false sharing: fixed calculations, no real threads and no clock, so every run prints the same numbers.
# We never measure speed. We count how many operations would have to wait for each other (same stripe, same cache line).
# Look for: more stripes cut collisions but never to zero; sharded counters remove shared writes but make reads a combine step;
# padding removes false sharing; locking stripes in a fixed order removes the deadlock pairs.
K = 24  # keyed operations, one per key "user:1" .. "user:24"
keys = [f'user:{i + 1}' for i in range(K)]


# A small, fixed string hash so every language agrees on it (a real map uses a stronger one).
def hash_key(s):
    h = 7
    for ch in s:
        h = (h * 31 + ord(ch)) % 1000003
    return h


def stripe_of(key, stripes):
    return hash_key(key) % stripes


def hundredths(n):
    return f'{n // 100}.{n % 100:02d}'


print('== 1. One lock vs N stripes: 24 operations on 24 different keys arrive together')
for stripes in [1, 2, 4, 8, 16]:
    load = [0] * stripes
    for k in keys:
        load[stripe_of(k, stripes)] += 1
    busiest = max(load)
    pairs = sum(c * (c - 1) // 2 for c in load)
    speedup = (K * 100) // busiest
    print(f'stripes={stripes:<3} busiest={busiest:<3} colliding pairs={pairs:<4} best-case speedup={hundredths(speedup)}x')
load8 = [0] * 8
for k in keys:
    load8[stripe_of(k, 8)] += 1
print('loads with 8 stripes: ' + ','.join(str(c) for c in load8))
print('get/put on one key takes 1 lock; size() over 8 stripes takes 8 locks, in index order 0..7')

print('== 2. Counter: 8 threads x 1000 increments')
T, N = 8, 1000
shared = 0
shared_writes = 0
for t in range(T):
    for n in range(N):
        shared += 1
        shared_writes += 1
print(f'one shared cell: writes to the shared cell={shared_writes} total={shared}')
cells = [0] * T
own_writes = 0
for t in range(T):
    for n in range(N):
        cells[t] += 1
        own_writes += 1
combined = 0
combine_reads = 0
for c in cells:
    combined += c
    combine_reads += 1
print(f'per-thread cells: writes to a shared cell=0 own-cell writes={own_writes} combine reads={combine_reads} total={combined}')

print('== 3. False sharing: 8 threads each own one 8-byte counter, cache line = 64 bytes')
LINE = 64
for stride in [8, 16, 32, 64]:
    on_line = {}
    for t in range(T):
        line = (t * stride) // LINE
        on_line[line] = on_line.get(line, 0) + 1
    sharing = 0
    invalidations = 0
    for c in on_line.values():
        if c > 1:
            sharing += c
            invalidations += c * N * (c - 1)
    print(f'stride={stride:<3} bytes: lines used={len(on_line)} threads sharing a line={sharing} worst-case invalidations={invalidations}')

print('== 4. Transfers lock two stripes (8 stripes): lock order and deadlock')
transfers = [('user:1', 'user:2'), ('user:2', 'user:1'), ('user:3', 'user:9'), ('user:9', 'user:3'), ('user:4', 'user:5'), ('user:5', 'user:6'), ('user:7', 'user:8'), ('user:8', 'user:7')]


def first(t, is_sorted):
    a, b = stripe_of(t[0], 8), stripe_of(t[1], 8)
    return (min(a, b), max(a, b)) if is_sorted else (a, b)


same_stripe = sum(1 for t in transfers if stripe_of(t[0], 8) == stripe_of(t[1], 8))
for is_sorted in [False, True]:
    bad = 0
    for i in range(len(transfers)):
        for j in range(i + 1, len(transfers)):
            a1, a2 = first(transfers[i], is_sorted)
            b1, b2 = first(transfers[j], is_sorted)
            if a1 != a2 and a1 == b2 and a2 == b1:
                bad += 1
    label = 'ascending stripe order' if is_sorted else 'argument order        '
    print(f'{label}: deadlock-prone pairs={bad}')
print(f'transfers whose two keys share one stripe={same_stripe}')
