# Renewing subscriptions in Python:
# proration, tax lines, and a renewal job that crashes and re-runs. With idempotency keys the replay never charges twice.
import sys

PERIOD = "2027-01"
TAX_PERCENT = 8
PERIOD_DAYS = 30
CRASH_AFTER = "sub_2"  # the job dies right after this charge succeeded, before it saved the result


class Crash(Exception):
    pass


def share(cents, num, den):
    # Whole-number money (cents) and integer division with half-up rounding, so every language agrees to the cent.
    return (cents * num * 2 + den) // (den * 2)


# Switching from a 3000 plan to a 6000 plan on day 10 of 30: credit the unused old days, charge the remaining new days.
days_left = PERIOD_DAYS - 10
credit = share(3000, days_left, PERIOD_DAYS)
charge = share(6000, days_left, PERIOD_DAYS)

subs = [
    {"id": "sub_1", "plan": 6000, "units": 120, "unit": 10},
    {"id": "sub_2", "plan": 3000, "units": 0, "unit": 10},
    {"id": "sub_3", "plan": 3000, "units": 50, "unit": 10},
]


def invoice_for(sub):
    usage = sub["units"] * sub["unit"]
    subtotal = sub["plan"] + usage
    tax = share(subtotal, TAX_PERCENT, 100)
    return {"plan": sub["plan"], "usage": usage, "subtotal": subtotal, "tax": tax, "total": subtotal + tax}


class Provider:
    # A pretend payment provider that remembers the key of every charge, like providers that support idempotency keys, such as Stripe, do.
    def __init__(self):
        self.charges = {}

    def charge(self, key, cents):
        if key not in self.charges:
            self.charges[key] = {"id": f"ch_{len(self.charges) + 1}", "cents": cents}
        return self.charges[key]

    def total(self):
        return sum(c["cents"] for c in self.charges.values())


class BillingService:
    def __init__(self, provider, keyed):
        self.provider = provider
        self.keyed = keyed
        self.calls = 0
        self.invoices = {}
        self.ledger = []
        self.skipped = 0

    def renew(self, sub, crash_here):
        self.calls += 1
        # Keyed: one key per subscription and period, the same on every run. Unkeyed: every attempt looks new.
        key = f"{sub['id']}:{PERIOD}" if self.keyed else f"run-{self.calls}"
        inv = self.invoices.get(key)
        if inv and inv["state"] == "paid":
            self.skipped += 1  # already done in an earlier run
            return
        if not inv:
            inv = {"key": key, **invoice_for(sub), "state": "charging"}  # saved BEFORE the charge
            self.invoices[key] = inv
        self.provider.charge(key, inv["total"])
        if crash_here:
            raise Crash()  # dies before saving the result
        inv["state"] = "paid"
        self.post(inv)

    def post(self, inv):
        # three entries that balance: money due from the provider until settlement, our revenue, and tax owed to the government
        self.ledger.append({"account": "receivable", "debit": inv["total"], "credit": 0})
        self.ledger.append({"account": "revenue", "debit": 0, "credit": inv["subtotal"]})
        self.ledger.append({"account": "tax_payable", "debit": 0, "credit": inv["tax"]})

    def run_job(self, crash_at):
        for sub in subs:
            self.renew(sub, sub["id"] == crash_at)


def two_runs(keyed):
    provider = Provider()
    service = BillingService(provider, keyed)
    try:
        service.run_job(CRASH_AFTER)  # first run crashes
    except Crash:
        pass
    service.run_job(None)  # the scheduler re-runs the whole job
    return provider, service


due = sum(invoice_for(s)["total"] for s in subs)
first = invoice_for(subs[0])
bad_provider, _ = two_runs(False)
good_provider, good_service = two_runs(True)
debits = sum(e["debit"] for e in good_service.ledger)
credits = sum(e["credit"] for e in good_service.ledger)

print(f"proration on day 10 of 30: credit {credit}, charge {charge}, net {charge - credit}")
print(f"sub_1 invoice: plan {first['plan']}  usage {first['usage']}  subtotal {first['subtotal']}  tax {first['tax']}  total {first['total']}")
print(f"total due: {due}")
print(f"without keys: provider charges {len(bad_provider.charges)}  charged {bad_provider.total()}  overcharged {bad_provider.total() - due}")
print(f"with keys:    provider charges {len(good_provider.charges)}  charged {good_provider.total()}  overcharged {good_provider.total() - due}")
print(f"ledger entries {len(good_service.ledger)}  debits {debits}  credits {credits}  skipped on replay {good_service.skipped}")
if good_provider.total() != due or debits != credits:
    sys.exit(1)
