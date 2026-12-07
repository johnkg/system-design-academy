# A request that crosses k services in a row, and how often "independent" releases are really lockstep.
# Fixed toy numbers, no randomness.
HOP_MS = 20

# 1. Availability is p^k and latency adds up, if the services fail independently and every call is needed.
for p in (0.999, 0.99):
    for k in (1, 2, 5, 10, 20):
        print(f"p {p:.3f}, k {k}: availability {p ** k:.3f}, latency {k * HOP_MS} ms")

# 2. Change history of 100 changes over 6 services. A change always touches its own service;
# when (i * 37) % 100 < coupling it also needs a change in the next service, so both must ship together.
for coupling in (0, 10, 30, 60, 100):
    lockstep = 0
    deploys = 0
    for i in range(100):
        together = (i * 37) % 100 < coupling
        if together:
            lockstep += 1
        deploys += 2 if together else 1
    print(f"coupling {coupling}: {lockstep} of 100 changes lockstep, {deploys} deploys, {deploys / 100:.3f} services per change")

# 3. Merging: a chain of 5 services merged into 3, same per-service availability 0.999 and 20 ms per hop.
for k in (5, 3):
    print(f"chain of {k}: availability {0.999 ** k:.3f}, latency {k * HOP_MS} ms")
