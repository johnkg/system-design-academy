# Orchestration vs choreography on a toy 5-step process: order, payment, inventory, shipping, notify.
# Toy counting model, no randomness. Assumptions are in the comments.
STEPS = 5


# 1. Add a new step after step `after` (0 = first, 5 = last).
# Orchestration: the coordinator is the only existing component that changes.
# Choreography: the step that follows must listen to the new step's event, and, if the new step can fail,
# every step before it must listen to the new failure event to undo its own work.
def orchestration_changes():
    return 1


def choreography_changes(after, needs_undo):
    return (1 if after < STEPS else 0) + (after if needs_undo else 0)


for after in (0, 2, 5):
    print(f"add step after {after}, undo needed: orchestration changes {orchestration_changes()}, choreography changes {choreography_changes(after, True)}")
print(f"add step after 2, no undo needed: orchestration changes {orchestration_changes()}, choreography changes {choreography_changes(2, False)}")
print(f"add step after 5, no undo needed: orchestration changes {orchestration_changes()}, choreography changes {choreography_changes(5, False)}")

# 2. Step `fail_at` fails after the earlier steps completed.
# Orchestration: 1 failure reply to the coordinator, then 1 undo command per completed step.
# Choreography: 1 failure event, then each completed step undoes its work and publishes one event for the one before it.
# Places to look for the process state: orchestration has one record, choreography has one per service that ran.
for fail_at in (2, 4, 5):
    done = fail_at - 1
    orch = 1 + done
    choreo = 1 + done
    print(f"fail at step {fail_at}: orchestration {orch} messages, 1 place to look; choreography {choreo} messages, {fail_at} places to look")

# 3. A cyclic event chain: find a loop in who-listens-to-whom.
listens_to = {
    "order": ["inventory"],
    "inventory": ["payment"],
    "payment": ["order"],
    "shipping": ["payment"],
}


def find_cycle(graph):
    state = {}
    path = []

    def visit(node):
        state[node] = 1
        path.append(node)
        for nxt in graph.get(node, []):
            if state.get(nxt) == 1:
                return path[path.index(nxt):] + [nxt]
            if not state.get(nxt):
                found = visit(nxt)
                if found:
                    return found
        path.pop()
        state[node] = 2
        return None

    for node in list(graph):
        if not state.get(node):
            found = visit(node)
            if found:
                return found
    return None


cycle = find_cycle(listens_to)
print(f"cycle found: {' -> '.join(cycle)}" if cycle else "no cycle")
del listens_to["payment"]
print("cycle found" if find_cycle(listens_to) else "no cycle after removing one listener")
