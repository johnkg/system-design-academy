# A latency budget for three pipeline designs, and a reply that stops when the user interrupts, in Python.
# All times are milliseconds. The numbers are an example budget, not measurements.
SILENCE_WAIT, NETWORK = 500, 100  # wait before the end of speech is declared, and the round trip to the device
BUDGET = 1200


def wait_for_each_stage():
    # recognise the whole recording, write the whole reply, synthesise all of it
    return SILENCE_WAIT + 800 + 1800 + 1200 + NETWORK


def streamed():
    # final transcript, first model token, first audio chunk
    return SILENCE_WAIT + 150 + 300 + 200 + NETWORK


def early_start(hit_percent):
    hit = SILENCE_WAIT + 300 + 200 + NETWORK            # the partial transcript was already right
    miss = streamed() + 300                             # restart after the final transcript changed, 300 ms of work wasted
    return (hit_percent * hit + (100 - hit_percent) * miss) // 100


def report(name, ms):
    verdict = f"{abs(ms - BUDGET)} ms {'over' if ms > BUDGET else 'under'} the {BUDGET} ms budget"
    print(f"{name}: first audio after {ms} ms, {verdict}")


report("wait for each stage", wait_for_each_stage())
report("stream between stages", streamed())
report("stream and start early (80% right)", early_start(80))

# Barge-in: the user speaks while the reply is playing, so the rest of the reply is cancelled.
CHUNKS, INTERRUPT_AFTER = 5, 2
played = min(INTERRUPT_AFTER, CHUNKS)
print(f"reply of {CHUNKS} chunks, user interrupts after chunk {INTERRUPT_AFTER}: {played} played, {CHUNKS - played} cancelled")
