# Without the pattern: the consumer polls the queue in a loop. A tiny deterministic scheduler replaces real
# threads (explicit ticks, consumer first, then producer) so the output is the same on every run.

PRODUCER_AT = 4  # the producer adds its job on this tick
queue: list[str] = []
polls = 0
wasted = 0

tick = 0
while True:
    tick += 1
    # consumer's turn: check the queue, and check again next tick if it was empty
    polls += 1
    if not queue:
        wasted += 1
        print(f"tick {tick}: consumer polls queue: empty (wasted poll {wasted})")
    else:
        print(f"tick {tick}: consumer polls queue: takes {queue.pop(0)}")
        break
    # producer's turn
    if tick == PRODUCER_AT:
        queue.append("job-1")
        print(f"tick {tick}: producer adds job-1")
print(f"polls: {polls}, wasted polls: {wasted}")
