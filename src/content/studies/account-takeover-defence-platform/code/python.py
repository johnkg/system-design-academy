# Rate limits per IP, account and device, a breached-password check, a risk score with step-up, session revocation,
# recovery-flow limits, an alert rule and the friction against fraud trade-off, in Python.
# All numbers are an example, not measurements. This is a defensive sketch: it counts and decides, it does not log in anywhere.
import hashlib

# 1. Limits per IP, per account and per device in one 10 minute window. The first limit that is passed names the reason.
LIMITS = [("ip", 30), ("account", 5), ("device", 10)]


def run_window(label, attempts):
    counts = {"ip": {}, "account": {}, "device": {}}
    limited = {"ip": 0, "account": 0, "device": 0}
    allowed = 0
    for attempt in attempts:
        reason = None
        for kind, limit in LIMITS:
            nxt = counts[kind].get(attempt[kind], 0) + 1
            counts[kind][attempt[kind]] = nxt
            if reason is None and nxt > limit:
                reason = kind
        if reason is None:
            allowed += 1
        else:
            limited[reason] += 1
    print(f"{label}: allowed {allowed}, limited by ip {limited['ip']}, by account {limited['account']}, by device {limited['device']}")


run_window("one IP tries 60 accounts", [{"ip": "ip-1", "account": f"user-{i}", "device": f"dev-{i}"} for i in range(1, 61)])
run_window("60 IPs try one account", [{"ip": f"ip-{i}", "account": "user-1", "device": f"dev-{i}"} for i in range(1, 61)])
run_window("300 IPs try 300 accounts once each", [{"ip": f"ip-{i}", "account": f"user-{i}", "device": f"dev-{i}"} for i in range(1, 301)])

# 2. A spread-out wave passes every per-key limit, so also watch the failure rate of the whole service against its normal rate.
BASELINE_FAIL_PCT = 8
for label, total, failed in [("normal ten minutes", 1000, 70), ("spread-out wave", 300, 285)]:
    pct = (100 * failed) // total
    print(f"{label}: {failed} of {total} failed ({pct}%), baseline {BASELINE_FAIL_PCT}%: {'flag a wave' if pct >= 3 * BASELINE_FAIL_PCT else 'normal'}")


# 3. Breached-password check. Only the first 5 hex characters of the hash leave the login service, and the match is made locally.
def sha256(text):
    return hashlib.sha256(text.encode("utf-8")).hexdigest()


breached = {}
for pw in ["password123", "letmein2020", "summer2019!"]:
    h = sha256(pw)
    breached.setdefault(h[:5], set()).add(h[5:])
for pw in ["password123", "correct horse battery staple"]:
    h = sha256(pw)
    found = h[5:] in breached.get(h[:5], set())
    print(f"{pw}: {'in a breach list, ask for a new password' if found else 'not in the list'}")

# 4. Risk score from signals, with a step-up and a block threshold.
WEIGHTS = {"newDevice": 30, "newCountry": 25, "hostingIp": 20, "manyAccountsFromIp": 25, "breachedPassword": 30}
STEP_UP = 30
BLOCK = 80


def risk(signals):
    score = sum(WEIGHTS[s] for s in signals)
    if score >= BLOCK:
        return score, "block and notify the user"
    return score, "step-up" if score >= STEP_UP else "allow"


cases = [[], ["newDevice"], ["newDevice", "newCountry"], ["newDevice", "hostingIp", "manyAccountsFromIp"], ["newDevice", "newCountry", "hostingIp", "manyAccountsFromIp"]]
for signals in cases:
    score, action = risk(signals)
    print(f"signals [{', '.join(signals)}]: score {score}, {action}")
for since in [120, 600]:  # a sensitive action asks again when the last step-up is older than 300 seconds
    print(f"change of payout account, last step-up {since} s ago: {'step-up' if since > 300 else 'allow'}")

# 5. Sessions: a token holds the account's session version, so one change revokes every session at once.
account = {"version": 1}
revoked_ids = set()


def check(token):
    if token["id"] in revoked_ids:
        return "revoked"
    return "valid" if token["version"] == account["version"] else "revoked, version is old"


s1 = {"id": "s1", "version": 1}
s2 = {"id": "s2", "version": 1}
print(f"s1 {check(s1)}, s2 {check(s2)}")
revoked_ids.add("s2")
print(f"after the user ends s2: s1 {check(s1)}, s2 {check(s2)}")
account["version"] += 1  # password reset
s3 = {"id": "s3", "version": account["version"]}
print(f"after a password reset: s1 {check(s1)}, s3 {check(s3)}")

# 6. Recovery: at most 3 reset requests an hour for an account, a token that works once for 900 seconds, one reply for every address.
RESET_TTL = 900
MAX_PER_HOUR = 3
requests = []


def request_reset(t, known):
    if not known:
        return "same reply, nothing sent"
    if len([r for r in requests if t - r < 3600]) >= MAX_PER_HOUR:
        return "same reply, refused by the limit"
    requests.append(t)
    return "same reply, link sent"


for t, known in [(0, True), (60, True), (120, True), (180, True), (200, False)]:
    print(f"reset request at {t} s, {'known' if known else 'unknown'} address: {request_reset(t, known)}")
used = set()


def use_link(link_id, issued_at, now):
    if link_id in used:
        return "refused, already used"
    if now - issued_at > RESET_TTL:
        return "refused, expired"
    used.add(link_id)
    return "password changed, sessions revoked, user notified"


for link_id, issued, now in [("link-1", 0, 600), ("link-1", 0, 700), ("link-2", 60, 961)]:
    print(f"{link_id} used at {now} s: {use_link(link_id, issued, now)}")

# 7. Friction against fraud at three step-up thresholds. 5 million sign-ins, 10,000 attacker sign-ins with the right password,
# 30 percent of accounts with MFA, 5 percent of challenged people give up.
LEGIT = 5000000
ATTACKER = 10000
MFA_PCT = 30
GIVE_UP_PCT = 5
for threshold, legit_tenths, caught_pct in [(30, 250, 96), (60, 40, 85), (90, 5, 40)]:
    challenged = (LEGIT * legit_tenths) // 1000
    gave_up = (challenged * GIVE_UP_PCT) // 100
    exposed = ATTACKER * (100 - MFA_PCT)
    takeovers = (exposed * (100 - caught_pct)) // 10000
    stopped = (exposed * caught_pct) // 10000
    tenths = (challenged * 10) // stopped
    print(f"threshold {threshold}: {challenged} challenged, {gave_up} gave up, {takeovers} takeovers, {tenths // 10}.{tenths % 10} challenged per takeover stopped")


# 8. An alert and the first steps of a playbook.
def severity(count):
    if count < 100:
        return "ticket"
    return "page the on-call engineer" if count < 1000 else "declare an incident"


flagged = 1050
print(f"{flagged} accounts flagged: {severity(flagged)}")
for i, step in enumerate(["revoke sessions and tokens", "require a password reset at next sign-in", "notify each user", "tighten the step-up threshold", "write the audit record"]):
    print(f"playbook step {i + 1}: {step} for {flagged} accounts")
