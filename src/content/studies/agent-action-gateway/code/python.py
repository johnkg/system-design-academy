# A policy check on tool and arguments, an idempotency store, short-lived tokens, a rate and spend cap, a kill switch
# and the size of the approval queue, in Python.
# All numbers are an example, not measurements.

# 1. Policy: the default is deny. A rule can look at the tool, an argument and where the data in the context came from.
AUTO_REFUND_MAX = 50  # dollars a refund can be without a human


def decide(tool, amount, untrusted_context):
    if tool == "read_order":
        return "allow"
    if tool == "refund":
        return "allow" if amount <= AUTO_REFUND_MAX else "hold"
    if tool == "send_email":
        return "hold" if untrusted_context else "allow"
    return "deny"  # no rule for this tool


calls = [("read_order", 0, True), ("refund", 30, False), ("refund", 120, False), ("send_email", 0, True), ("send_email", 0, False), ("delete_customer", 0, False)]
for tool, amount, untrusted in calls:
    print(f"{tool} amount {amount} untrusted context {str(untrusted).lower()}: {decide(tool, amount, untrusted)}")

# 2. Idempotency: the first result is stored under the key, and a retry gets it back without calling the tool.
store = {}
refunds_made = 0


def refund(key, amount):
    global refunds_made
    if key in store:
        return "replayed" if store[key][0] == amount else "refused, key used with other arguments"
    refunds_made += 1
    store[key] = (amount, "done")
    return "executed"


for key, amount in [("run7-step3", 120), ("run7-step3", 120), ("run7-step3", 2000)]:
    print(f"refund {key} {amount}: {refund(key, amount)}")
print(f"refunds made: {refunds_made}")

# 3. A scoped token that lives 300 seconds.
TTL = 300
issued_at = 0
for now in (200, 301):
    print(f"token used at {now} s: {'valid' if now - issued_at <= TTL else 'expired'}")

# 4. A hijacked agent tries a 200 dollar refund over and over, at 20 attempts a minute, until the kill switch is used.
def attack(rate, cap, amount, threshold, attempts, minutes):
    per_minute = min(attempts, rate)
    allowed = per_minute * minutes
    rate_rejected = (attempts - per_minute) * minutes
    if amount > threshold:
        return 0, allowed, 0, rate_rejected, 0
    executed = min(allowed, cap // amount)
    return executed, 0, allowed - executed, rate_rejected, executed * amount


def report(label, rate, cap, threshold, minutes):
    executed, held, cap_refused, rate_rejected, money = attack(rate, cap, 200, threshold, 20, minutes)
    print(f"{label}: executed {executed}, held {held}, refused by cap {cap_refused}, refused by rate {rate_rejected}, money moved {money} dollars")


report("rate 60, cap 5000, threshold 500, kill after 10 min", 60, 5000, 500, 10)
report("rate 60, cap 20000, threshold 500, kill after 10 min", 60, 20000, 500, 10)
report("rate 60, cap 20000, threshold 500, kill after 1 min", 60, 20000, 500, 1)
report("rate 60, cap 5000, threshold 100, kill after 10 min", 60, 5000, 100, 10)
report("rate 5, cap 5000, threshold 100, kill after 10 min", 5, 5000, 100, 10)

# 5. Size of the approval queue.
calls_per_day = 100000 * 12
for per_mille in (5, 20):  # tenths of a percent: 0.5 and 2.0
    held = calls_per_day * per_mille // 1000
    hours_x100 = held * 90 * 100 // 3600  # review hours, in hundredths
    reviewers = (hours_x100 * 10 + 48 * 100 - 1) // (48 * 100)  # 4.8 productive hours is 48 tenths
    print(f"{per_mille / 10:.1f}% held: {held} reviews a day, {hours_x100 // 100} hours, {reviewers} reviewers")

# 6. Kill switch: a flag the gateway reads on every call.
killed = set()
for step in ("call", "kill agent-17", "call"):
    if step.startswith("kill"):
        killed.add(step.split()[1])
        print("kill switch set for agent-17")
    else:
        print(f"agent-17 call: {'refused, agent disabled' if 'agent-17' in killed else 'checked by policy'}")
