# A tiny contract checker: each consumer lists the fields and types it reads, the provider response is a list of
# (field, type) pairs, extra fields are ignored. Runs six provider changes and compares with a strict schema diff.

BASE = [("id", "int"), ("name", "string"), ("email", "string"), ("plan", "string"), ("balance", "int"), ("nickname", "string")]

CONSUMERS = [
    ("web", [("id", "int"), ("name", "string"), ("email", "string")]),
    ("mobile", [("id", "int"), ("name", "string")]),
    ("billing", [("id", "int"), ("plan", "string"), ("balance", "int")]),
]


def remove(resp, field):
    return [(f, t) for f, t in resp if f != field]


def rename(resp, field, new_name):
    return [(new_name if f == field else f, t) for f, t in resp]


def add(resp, field, type_name):
    return resp + [(field, type_name)]


def retype(resp, field, type_name):
    return [(f, type_name if f == field else t) for f, t in resp]


def check(expected, resp):
    actual = dict(resp)
    problems = []
    for field, type_name in expected:
        if field not in actual:
            problems.append(f"{field} missing")
        elif actual[field] != type_name:
            problems.append(f"{field} is {actual[field]}, expected {type_name}")
    return problems


def strict_diff(resp):
    old, new = dict(BASE), dict(resp)
    removed = sum(1 for f in old if f not in new)
    added = sum(1 for f in new if f not in old)
    changed = sum(1 for f in old if f in new and old[f] != new[f])
    return removed + added + changed


SCENARIOS = [
    ("baseline", BASE),
    ("remove email", remove(BASE, "email")),
    ("rename name to full_name", rename(BASE, "name", "full_name")),
    ("add locale", add(BASE, "locale", "string")),
    ("balance becomes string", retype(BASE, "balance", "string")),
    ("remove nickname", remove(BASE, "nickname")),
]

total_failures = 0
total_flags = 0
for label, resp in SCENARIOS:
    print(f"scenario: {label}")
    broken = 0
    for name, expected in CONSUMERS:
        problems = check(expected, resp)
        if problems:
            broken += 1
            print(f"  {name}: FAIL ({'; '.join(problems)})")
        else:
            print(f"  {name}: pass")
    verdict = "can deploy" if broken == 0 else "cannot deploy"
    flags = strict_diff(resp)
    print(f"  can-i-deploy: {verdict} ({broken} of {len(CONSUMERS)} consumers broken)")
    print(f"  strict schema diff: {flags} changes flagged")
    total_failures += broken
    total_flags += flags

print(f"total: {total_failures} consumer failures, {total_flags} strict schema flags")
