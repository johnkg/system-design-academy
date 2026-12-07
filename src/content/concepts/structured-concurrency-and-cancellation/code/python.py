# Structured concurrency and cancellation: a deterministic simulation on a VIRTUAL clock (plain numbers, no real timers).
# A parent starts three child tasks. Each task is a list of steps; the end of a step is an await point where it may check the cancel token.
# Look for: fire-and-forget leaves orphan work and unseen errors; a scope that never checks the token waits for everything;
# a scope with checks stops at the next await point, runs cleanup, and leaves no orphan.
import asyncio

CLEANUP = 10  # virtual ms of cleanup a cancelled task runs (closing a connection, releasing a lock)
NONE = 1000000  # "never" on the virtual clock
TASKS = [
    {'name': 'profile', 'steps': [20, 20, 20], 'fails': False},
    {'name': 'orders', 'steps': [25, 25], 'fails': True},
    {'name': 'recs', 'steps': [40, 40, 40, 40], 'fails': False},
]


# mode: 'loose' (fire and forget), 'scope' (scope waits, tasks never check the token), 'checked' (scope plus token checks)
def simulate(mode, fail, deadline):
    fail_at = sum(TASKS[1]['steps']) if fail else NONE
    signal = min(fail_at, deadline)  # when the parent decides to stop: first failure or the deadline
    rows = []
    for t in TASKS:
        ends, acc = [], 0
        for s in t['steps']:
            acc += s
            ends.append(acc)
        work_end = sum(t['steps'])
        status = 'failed' if t['fails'] and fail else 'done'
        if mode == 'checked':
            # the token is checked before each step after the first, so the last boundary never checks
            for k in range(len(ends) - 1):
                if ends[k] >= signal:
                    work_end = ends[k]
                    status = 'cancelled'
                    break
        end = work_end + CLEANUP if status == 'cancelled' else work_end
        rows.append({'work_end': work_end, 'status': status, 'end': end})
    last_end = max(r['end'] for r in rows)
    exit_at = signal if mode == 'loose' and signal != NONE else last_end
    orphan = unseen = wasted = 0
    for r in rows:
        if mode == 'loose':
            orphan += max(0, r['work_end'] - exit_at)
            if r['status'] == 'failed' and r['end'] > exit_at:
                unseen += 1
        if signal != NONE:
            wasted += max(0, r['work_end'] - signal)
    cancelled = sum(1 for r in rows if r['status'] == 'cancelled')
    return {'exit': exit_at, 'last_end': last_end, 'orphan': orphan, 'wasted': wasted, 'cancelled': cancelled, 'unseen': unseen}


cases = [
    ('orders fails at 50, no deadline', True, NONE),
    ('nothing fails, deadline 100', False, 100),
    ('orders fails at 50, deadline 40', True, 40),
    ('nothing fails, no deadline', False, NONE),
]
for label, fail, deadline in cases:
    print(f'== {label}')
    for mode in ['loose', 'scope', 'checked']:
        r = simulate(mode, fail, deadline)
        print(f"{mode:<8} parent exits={r['exit']:<4} last work ends={r['last_end']:<4} orphan work={r['orphan']:<4} work after stop={r['wasted']:<4} cancelled={r['cancelled']} unseen errors={r['unseen']}")


# The real shape in Python 3.11+: asyncio.TaskGroup is a scope. Leaving the `async with` block waits for every child; the first
# child that raises cancels its siblings (CancelledError is thrown in at their next await) and the errors come out as an ExceptionGroup.
async def self_check():
    steps = 0

    async def slow():
        nonlocal steps
        for _ in range(5):
            await asyncio.sleep(0)  # an await point: this is where cancellation lands
            steps += 1

    async def broken():
        await asyncio.sleep(0)
        raise RuntimeError('boom')

    try:
        async with asyncio.TaskGroup() as tg:
            tg.create_task(slow())
            tg.create_task(broken())
    except* RuntimeError as group:
        assert str(group.exceptions[0]) == 'boom' and steps < 5
    else:
        raise AssertionError('scope should have raised')


asyncio.run(self_check())
