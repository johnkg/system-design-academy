# Lock-free and compare-and-swap: a tiny deterministic scheduler runs EVERY interleaving of the threads' steps.
# There are no real threads and no clock: a step is one indivisible action, and between two steps any other runnable thread may go first.
# Look for: a CAS retry loop is correct in every schedule but pays in failed swaps as threads are added, one thread can lose
# several times in a row while the others finish, and a plain CAS cannot tell A, B, A from "nothing changed" (the ABA problem).
# Python has no user-level compare-and-swap primitive: the swap is a model here (in real code you would hold a lock around it).

# ---- Part 1: a shared counter. R read into a private copy, C compare-and-swap copy -> copy+1 (retry on failure),
# ---- L lock, W write copy+1, U unlock.
COUNTER = {'lock': ['L', 'R', 'W', 'U'], 'cas': ['R', 'C']}


def counter_program(variant, iters):
    return COUNTER[variant] * iters


def counter_runnable(st, prog, i):
    if st['pc'][i] >= len(prog):
        return False
    return not (prog[st['pc'][i]] == 'L' and st['owner'] != -1)


# Executes one step of thread i and returns the new state (the old one is left alone).
def counter_step(st, prog, i):
    s = {'shared': st['shared'], 'owner': st['owner'], 'pc': st['pc'][:], 'tmp': st['tmp'][:], 'fails': st['fails'][:]}
    op = prog[s['pc'][i]]
    s['pc'][i] += 1
    if op == 'R':
        s['tmp'][i] = s['shared']
    elif op == 'W':
        s['shared'] = s['tmp'][i] + 1
    elif op == 'L':
        s['owner'] = i
    elif op == 'U':
        s['owner'] = -1
    elif op == 'C':
        if s['shared'] == s['tmp'][i]:
            s['shared'] = s['tmp'][i] + 1
        else:
            s['pc'][i] -= 2
            s['fails'][i] += 1
    return s


# Depth-first walk over every schedule. Counts schedules, wrong totals, and the worst retry cost seen.
def explore_counter(variant, threads, iters):
    prog = counter_program(variant, iters)
    expected = threads * iters
    start = {'shared': 0, 'owner': -1, 'pc': [0] * threads, 'tmp': [0] * threads, 'fails': [0] * threads}
    r = {'total': 0, 'wrong': 0, 'worstFails': 0, 'worstOne': 0}

    def walk(st):
        ready = [i for i in range(threads) if counter_runnable(st, prog, i)]
        if not ready:
            r['total'] += 1
            if st['shared'] != expected:
                r['wrong'] += 1
            total = sum(st['fails'])
            if total > r['worstFails']:
                r['worstFails'] = total
            one = max(st['fails'])
            if one > r['worstOne']:
                r['worstOne'] = one
            return
        for i in ready:
            walk(counter_step(st, prog, i))

    walk(start)
    return r


# ---- Part 2: the ABA problem on a stack of nodes 1, 2, 3 (node 1 on top, 0 means none).
# Thread 0 pops once: R reads top and its next node, C swaps top to that next node only if top is still the same
# (and, for the tagged variant, only if the version counter is also unchanged).
# Thread 1 pops twice (P, P) and then pushes back the first node it popped (H).
# Three nodes, one pop by thread 0, two pops and one push by thread 1: exactly 1 node should remain.
ABA_PROGS = [['R', 'C'], ['P', 'P', 'H']]


def stack_step(st, tagged, t):
    s = {'top': st['top'], 'ver': st['ver'], 'next': st['next'][:], 'pc': st['pc'][:], 'tmp': st['tmp'][:], 'popped': st['popped'][:], 'fails': st['fails']}
    op = ABA_PROGS[t][s['pc'][t]]
    s['pc'][t] += 1
    if op == 'R':
        s['tmp'] = [s['top'], s['next'][s['top']], s['ver']]
    elif op == 'C':
        if s['top'] == s['tmp'][0] and (not tagged or s['ver'] == s['tmp'][2]):
            s['top'] = s['tmp'][1]
            s['ver'] += 1
        else:
            s['pc'][t] -= 2
            s['fails'] += 1
    elif op == 'P':
        if s['top'] != 0:
            s['popped'].append(s['top'])
            s['top'] = s['next'][s['top']]
            s['ver'] += 1
    elif op == 'H':
        if len(s['popped']) > 0:
            n = s['popped'][0]
            s['next'][n] = s['top']
            s['top'] = n
            s['ver'] += 1
    return s


def stack_length(st):
    n = 0
    at = st['top']
    while at != 0 and n < 10:
        n += 1
        at = st['next'][at]
    return n


def explore_stack(tagged):
    start = {'top': 1, 'ver': 0, 'next': [0, 2, 3, 0], 'pc': [0, 0], 'tmp': [0, 0, 0], 'popped': [], 'fails': 0}
    r = {'total': 0, 'wrong': 0, 'example': '-', 'failedSwaps': 0}
    trail = []

    def walk(st):
        ready = [t for t in range(2) if st['pc'][t] < len(ABA_PROGS[t])]
        if not ready:
            r['total'] += 1
            r['failedSwaps'] += st['fails']
            if stack_length(st) != 1:
                r['wrong'] += 1
                if r['example'] == '-':
                    r['example'] = ''.join(str(t) for t in trail)
            return
        for t in ready:
            trail.append(t)
            walk(stack_step(st, tagged, t))
            trail.pop()

    walk(start)
    return r


print('== counter: every thread adds 1 per increment, so the total must equal threads x increments')
for threads, iters in [(2, 1), (3, 1), (2, 2)]:
    print(f'-- {threads} threads x {iters} increments')
    for variant in ['lock', 'cas']:
        r = explore_counter(variant, threads, iters)
        print(f"{variant:<5} interleavings={r['total']:<6} wrong={r['wrong']:<4} worst failed swaps={r['worstFails']:<3} worst for one thread={r['worstOne']}")
print('== ABA: stack 1,2,3 on top to bottom; exactly 1 node should remain')
for tagged in [False, True]:
    r = explore_stack(tagged)
    name = 'tagged' if tagged else 'plain'
    print(f"{name:<6} interleavings={r['total']:<4} wrong={r['wrong']:<3} failed swaps={r['failedSwaps']:<3} first bad schedule={r['example']}")
