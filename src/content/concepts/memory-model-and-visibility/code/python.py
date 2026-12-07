# Memory model and visibility: a tiny deterministic scheduler runs EVERY order of the threads' steps (no real threads, no clock).
# Each thread has a private cache. A plain write lands in the writer's cache first and reaches shared memory later,
# as a separate step that may happen in any order. A plain read fills the cache once and then reuses that copy.
# Look for: plain code shows stale and out-of-order values in many schedules; a volatile write/read or a lock
# removes them in every schedule. Lowercase letters in a schedule are writes reaching memory (f = flag, d = data).
# Variables: 0 is the flag (stop, ready or instance), 1 is the data. Empty cache slot = -1.
SCENARIOS = {
    'stop': {
        'main': {'plain': [('w', 0, 1)], 'volatile': [('v', 0, 1)], 'lock': [('L',), ('w', 0, 1), ('U',)]},
        'other': {
            'plain': [('rE', 0), ('rE', 0), ('rE', 0)],
            'volatile': [('qE', 0), ('qE', 0), ('qE', 0)],
            'lock': [('L',), ('rE', 0), ('U',), ('L',), ('rE', 0), ('U',), ('L',), ('rE', 0), ('U',)],
        },
    },
    'publish': {
        'main': {
            'plain': [('w', 1, 42), ('w', 0, 1)],
            'volatile': [('w', 1, 42), ('v', 0, 1)],
            'lock': [('L',), ('w', 1, 42), ('w', 0, 1), ('U',)],
        },
        'other': {'plain': [('rZ', 0), ('r', 1)], 'volatile': [('qZ', 0), ('r', 1)], 'lock': [('L',), ('rZ', 0), ('r', 1), ('U',)]},
    },
    'dcl': {
        'main': {
            'plain': [('L',), ('w', 1, 42), ('w', 0, 1), ('U',)],
            'volatile': [('L',), ('w', 1, 42), ('v', 0, 1), ('U',)],
            'lock': [('L',), ('w', 1, 42), ('w', 0, 1), ('U',)],
        },
        'other': {'plain': [('rZ', 0), ('r', 1)], 'volatile': [('qZ', 0), ('r', 1)], 'lock': [('L',), ('rZ', 0), ('r', 1), ('U',)]},
    },
}


def clone(st):
    return {
        'mem': st['mem'][:], 'owner': st['owner'], 'pc': st['pc'][:],
        'cache': [c[:] for c in st['cache']], 'pend': [p[:] for p in st['pend']], 'stale': st['stale'], 'out': st['out'],
    }


def runnable(st, progs, i):
    if st['pc'][i] >= len(progs[i]):
        return False
    return not (progs[i][st['pc'][i]][0] == 'L' and st['owner'] != -1)


def flush_all(s, i):
    for x in range(2):
        if s['pend'][i][x]:
            s['mem'][x] = s['cache'][i][x]
            s['pend'][i][x] = False


# Executes one step of thread i and returns the new state (the old one is left alone).
def step(st, progs, i):
    s = clone(st)
    op = progs[i][s['pc'][i]]
    kind = op[0]
    s['pc'][i] += 1
    if kind == 'L':
        s['owner'] = i
        s['cache'][i] = [-1, -1]
    elif kind == 'U':
        flush_all(s, i)
        s['owner'] = -1
    elif kind == 'w':
        s['cache'][i][op[1]] = op[2]
        s['pend'][i][op[1]] = True
    elif kind == 'v':
        s['cache'][i][op[1]] = op[2]
        s['pend'][i][op[1]] = True
        flush_all(s, i)
    else:
        x = op[1]
        if kind[0] == 'q' or s['cache'][i][x] == -1:
            s['cache'][i][x] = s['mem'][x]
        v = s['cache'][i][x]
        if v != s['mem'][x]:
            s['stale'] += 1
        if x == 1:
            s['out'] = v
        if (kind[1:] == 'E' and v == 1) or (kind[1:] == 'Z' and v == 0):
            s['pc'][i] = len(progs[i])
            if s['owner'] == i:
                s['owner'] = -1
    return s


# Plain writes reach memory one at a time, in any order: thread i publishes variable x.
def flush(st, i, x):
    s = clone(st)
    s['mem'][x] = s['cache'][i][x]
    s['pend'][i][x] = False
    return s


# stop: how many reads were stale. publish and dcl: 0 reader saw nothing yet, 1 saw the data, 2 saw the flag but not the data.
def outcome(scenario, st):
    if scenario == 'stop':
        return st['stale']
    if st['out'] == -1:
        return 0
    return 1 if st['out'] == 42 else 2


# Depth-first walk over every schedule. Returns how many there were and how many ended with a bad result.
def explore(scenario, variant):
    progs = [SCENARIOS[scenario]['main'][variant], SCENARIOS[scenario]['other'][variant]]
    start = {'mem': [0, 0], 'owner': -1, 'pc': [0, 0], 'cache': [[-1, -1], [-1, -1]], 'pend': [[False, False], [False, False]], 'stale': 0, 'out': -1}
    r = {'total': 0, 'bad': 0, 'example': '-'}
    trail = []

    def walk(st):
        moves = [(i, -1) for i in range(2) if runnable(st, progs, i)]
        moves += [(i, x) for i in range(2) for x in range(2) if st['pend'][i][x]]
        if not moves:
            r['total'] += 1
            o = outcome(scenario, st)
            if (o > 0) if scenario == 'stop' else (o == 2):
                r['bad'] += 1
                if r['example'] == '-':
                    r['example'] = ''.join(trail)
            return
        for i, x in moves:
            trail.append('AB'[i] if x == -1 else 'fd'[x])
            walk(step(st, progs, i) if x == -1 else flush(st, i, x))
            trail.pop()

    walk(start)
    return r


for scenario in ['stop', 'publish', 'dcl']:
    print(f'== {scenario}')
    for variant in ['plain', 'volatile', 'lock']:
        r = explore(scenario, variant)
        print(f"{variant:<9} schedules={r['total']:<6} bad={r['bad']:<6} first bad schedule={r['example']}")
