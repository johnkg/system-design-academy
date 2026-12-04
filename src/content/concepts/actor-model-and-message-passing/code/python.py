# A toy actor: a bounded mailbox, one message handled at a time, deterministic ticks.
# Two senders (A on odd arrivals, B on even arrivals) send to one actor.

TICKS = 60


def arrives(t, rate):
    # rate messages per 10 ticks, spread evenly with integer math
    return (t + 1) * rate // 10 > t * rate // 10


def simulate(rate, cost, capacity, mode):
    mailbox = []          # message ids waiting, oldest first
    backlog = []          # sender side queue (backpressure mode only)
    busy = 0              # ticks left on the current message
    current = None
    sent = dropped = processed = max_depth = 0
    log = []
    for t in range(TICKS):
        if arrives(t, rate):
            sent += 1
            name = "A" if sent % 2 == 1 else "B"
            msg = name + str((sent + 1) // 2)
            if mode == "drop":
                if len(mailbox) < capacity:
                    mailbox.append(msg)
                else:
                    dropped += 1
            else:
                backlog.append(msg)
        if mode == "backpressure":
            while backlog and len(mailbox) < capacity:
                mailbox.append(backlog.pop(0))
        max_depth = max(max_depth, len(mailbox))
        if busy == 0 and mailbox:
            current = mailbox.pop(0)
            busy = cost
        if busy > 0:
            busy -= 1
            if busy == 0:
                processed += 1
                log.append(current)
    return sent, dropped, processed, max_depth, len(mailbox), len(backlog), log


def per_sender_order_kept(log):
    last = {"A": 0, "B": 0}
    for m in log:
        n = int(m[1:])
        if n <= last[m[0]]:
            return False
        last[m[0]] = n
    return True


for mode in ("drop", "backpressure"):
    sent, dropped, processed, max_depth, depth, backlog, log = simulate(8, 2, 8, mode)
    print("mode=%s sent=%d processed=%d dropped=%d" % (mode, sent, processed, dropped))
    print("  max mailbox depth=%d final depth=%d sender backlog=%d" % (max_depth, depth, backlog))
    print("  first handled: " + " ".join(log[:6]))
    print("  per-sender order kept: " + ("yes" if per_sender_order_kept(log) else "no"))

sent, dropped, processed, max_depth, depth, backlog, log = simulate(4, 2, 8, "drop")
print("slow sender: sent=%d processed=%d dropped=%d max depth=%d" % (sent, processed, dropped, max_depth))
