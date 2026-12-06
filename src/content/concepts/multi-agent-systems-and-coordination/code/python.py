# Multi-agent toy models in Python. All numbers are made-up examples, not measurements.
BASE = 1000  # tokens of instructions and tools every call reads
MSG = 400  # tokens of output per message

# 1. A chain of handoffs where each step is right with probability p, independently.
for n in (1, 3, 5, 10):
    chance = 1.0
    for _ in range(n):
        chance *= 0.95
    print(f"chain of {n} handoffs at 0.95 each: {chance:.3f}")


# 2. Tokens for 4 independent subtasks. A call reads the base plus everything said so far in its context.
def sequential_tokens(calls):
    total = 0
    for i in range(calls):
        total += BASE + MSG * i + MSG  # read the earlier messages, write one
    return total


subtasks, rounds = 4, 3
single = sequential_tokens(subtasks)  # one agent, one growing context, 4 calls in order
plan = BASE + 300  # orchestrator reads the task and writes a 300 token plan
workers = subtasks * (BASE + MSG)  # each worker starts fresh: no shared history
synth = 300 + MSG * subtasks + MSG  # orchestrator reads the 4 results and writes the answer
orchestrated = plan + workers + synth
debate = sequential_tokens(subtasks * rounds)  # 4 agents, 3 rounds, one shared transcript
print(f"one agent in order: {single} tokens, {subtasks} calls in a row")
print(f"orchestrator and {subtasks} workers: {orchestrated} tokens, 3 calls in a row")
print(f"debate of {subtasks} agents, {rounds} rounds: {debate} tokens, {subtasks * rounds} calls in a row")

# 3. Shared scratchpad against one owner reading a mailbox. Budget 10, two agents each spend 6.
shared = 10
read_a = read_b = shared  # both read before either writes
shared = read_a - 6
shared = read_b - 6  # the second write overwrites the first
print(f"shared state: budget left {shared}, spent 12 of 10")
owned, accepted, rejected = 10, 0, 0
for ask in (6, 6):  # the owner handles one message at a time
    if ask <= owned:
        owned -= ask
        accepted += 1
    else:
        rejected += 1
print(f"owner with mailbox: budget left {owned}, accepted {accepted}, rejected {rejected}")
