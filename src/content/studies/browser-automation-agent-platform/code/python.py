# A browser agent's step loop with its stop rules, a domain allow list checked on every hop, a credential vault that
# the model never reads from, and the cost of a task, in Python.
# Every number is an illustration, not a measurement. Money is in millionths of a dollar so the arithmetic stays exact.
MAX_STEPS, WALL_SECONDS, REPEAT_LIMIT = 10, 120, 3


def action_at(kind, i):
    # A scripted agent: the action it picks at step i and the page it sees (a short page id).
    if kind == "happy":
        return (["open", "type", "click", "scroll", "click", "done"][i], "p" + str(i))
    if kind == "popup":
        return ("open", "p0") if i == 0 else ("click7", "popup")
    if kind == "scroll":
        return ("scroll", "s" + str(i))
    return ("click", "d" + str(i))


def run_loop(kind, seconds_per_step):
    elapsed, last, repeats = 0, None, 0
    for i in range(MAX_STEPS):
        action, page = action_at(kind, i)
        steps = i + 1
        elapsed += seconds_per_step
        if action == "done":
            return "finished", steps
        repeats = repeats + 1 if (action, page) == last else 1
        last = (action, page)
        if repeats > REPEAT_LIMIT:
            return "stopped, same action on the same page", steps
        if elapsed >= WALL_SECONDS:
            return "stopped, wall-clock limit", steps
    return "stopped, step budget", MAX_STEPS


for kind, secs in [("happy", 6), ("popup", 6), ("scroll", 6), ("slow", 20)]:
    reason, steps = run_loop(kind, secs)
    print(f"{kind}: {reason} after {steps} steps")

# Domain allow list: the host or a subdomain of it, matched on a dot boundary, and checked on every redirect hop.
ALLOW = ["example.org", "shop.example.com"]


def allowed(host):
    return any(host == a or host.endswith("." + a) for a in ALLOW)


for host in ["example.org", "www.example.org", "example.org.evil.net", "notexample.org", "shop.example.com", "203.0.113.9"]:
    print(f"{host}: {'allowed' if allowed(host) else 'blocked'}")
chain = ["shop.example.com", "pay.example.org", "evil.example.net"]
for hop, host in enumerate(chain, 1):
    if not allowed(host):
        print(f"redirect chain: blocked at hop {hop} ({host})")
        break

# Credential vault: the model writes a reference, the executor fills the real value only on a host the secret is bound to.
VAULT = {"shop_password": ("s3cret-pass", "shop.example.com")}
transcript = []


def fill(ref, host):
    value, bound = VAULT[ref]
    ok = host == bound
    transcript.append(f"type {{{{vault:{ref}}}}} on {host} -> {'filled' if ok else 'refused, host not bound'}")
    return value if ok else None


typed = [fill("shop_password", "shop.example.com"), fill("shop_password", "pay.example.org")]
for line in transcript:
    print(line)
leaks = sum(1 for line in transcript if "s3cret-pass" in line)
print(f"values typed into pages: {sum(1 for t in typed if t)}, secret values in the model transcript: {leaks}")

# Capacity and cost. Tokens per step are the same every step, which a real history is not.
TASKS, PEAK_TIMES, STEPS, SECS, PERSON_PERCENT, WAIT, HEADROOM = 200000, 5, 25, 6, 5, 120, 25
held = STEPS * SECS + PERSON_PERCENT * WAIT // 100
busy_num = TASKS * PEAK_TIMES * held * (100 + HEADROOM)
capacity = -(-busy_num // (86400 * 100))
hosts = -(-(capacity * 1536) // (128 * 1024))
print(f"session held {held} s, capacity {capacity} sessions, {hosts} hosts")
IN_TOK, OUT_TOK, PRICE_IN, PRICE_OUT = 6000, 300, 3, 15   # tokens per step, millionths of a dollar per token
step_cost = IN_TOK * PRICE_IN + OUT_TOK * PRICE_OUT
host_per_task = hosts * 24 * 250 * 10000 // TASKS         # host price 250 cents an hour, converted to millionths


def money(micro):
    return f"${micro // 1000000}.{(micro % 1000000) // 100:04d}"


print(f"model cost {money(step_cost * STEPS)}, host cost {money(host_per_task)}, total {money(step_cost * STEPS + host_per_task)} per task")
print(f"a task that runs to the 30 step budget costs {money(step_cost * 30 + host_per_task)}")
