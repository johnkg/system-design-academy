// Renewing subscriptions in JavaScript:
// proration, tax lines, and a renewal job that crashes and re-runs. With idempotency keys the replay never charges twice.

const PERIOD = '2027-01';
const TAX_PERCENT = 8;
const PERIOD_DAYS = 30;
const CRASH_AFTER = 'sub_2'; // the job dies right after this charge succeeded, before it saved the result

class Crash extends Error {}

// Whole-number money (cents) and integer division with half-up rounding, so every language agrees to the cent.
const share = (cents, num, den) => Math.floor((cents * num * 2 + den) / (den * 2));

// Switching from a 3000 plan to a 6000 plan on day 10 of 30: credit the unused old days, charge the remaining new days.
const daysLeft = PERIOD_DAYS - 10;
const credit = share(3000, daysLeft, PERIOD_DAYS);
const charge = share(6000, daysLeft, PERIOD_DAYS);

const subs = [
  { id: 'sub_1', planCents: 6000, usageUnits: 120, unitCents: 10 },
  { id: 'sub_2', planCents: 3000, usageUnits: 0, unitCents: 10 },
  { id: 'sub_3', planCents: 3000, usageUnits: 50, unitCents: 10 },
];

function invoiceFor(sub) {
  const usage = sub.usageUnits * sub.unitCents;
  const subtotal = sub.planCents + usage;
  const tax = share(subtotal, TAX_PERCENT, 100);
  return { plan: sub.planCents, usage, subtotal, tax, total: subtotal + tax };
}

// A pretend payment provider that remembers the key of every charge, like providers that support idempotency keys, such as Stripe, do.
class Provider {
  constructor() { this.charges = new Map(); }
  charge(key, cents) {
    if (!this.charges.has(key)) this.charges.set(key, { id: `ch_${this.charges.size + 1}`, cents });
    return this.charges.get(key);
  }
  total() { let t = 0; for (const c of this.charges.values()) t += c.cents; return t; }
}

class BillingService {
  constructor(provider, keyed) { this.provider = provider; this.keyed = keyed; this.calls = 0; this.invoices = new Map(); this.ledger = []; this.skipped = 0; }

  renew(sub, crashHere) {
    this.calls += 1;
    // Keyed: one key per subscription and period, the same on every run. Unkeyed: every attempt looks new.
    const key = this.keyed ? `${sub.id}:${PERIOD}` : `run-${this.calls}`;
    let inv = this.invoices.get(key);
    if (inv && inv.state === 'paid') { this.skipped += 1; return; } // already done in an earlier run
    if (!inv) { inv = { key, ...invoiceFor(sub), state: 'charging' }; this.invoices.set(key, inv); } // saved BEFORE the charge
    this.provider.charge(key, inv.total);
    if (crashHere) throw new Crash(); // dies before saving the result
    inv.state = 'paid';
    this.post(inv);
  }

  post(inv) { // three entries that balance: money due from the provider until settlement, our revenue, and tax owed to the government
    this.ledger.push({ account: 'receivable', debit: inv.total, credit: 0 });
    this.ledger.push({ account: 'revenue', debit: 0, credit: inv.subtotal });
    this.ledger.push({ account: 'tax_payable', debit: 0, credit: inv.tax });
  }

  runJob(crashAt) {
    for (const sub of subs) this.renew(sub, sub.id === crashAt);
  }
}

function twoRuns(keyed) {
  const provider = new Provider();
  const service = new BillingService(provider, keyed);
  try { service.runJob(CRASH_AFTER); } catch (e) { if (!(e instanceof Crash)) throw e; } // first run crashes
  service.runJob(null); // the scheduler re-runs the whole job
  return { provider, service };
}

const due = subs.reduce((s, x) => s + invoiceFor(x).total, 0);
const first = invoiceFor(subs[0]);
const bad = twoRuns(false);
const good = twoRuns(true);
const debits = good.service.ledger.reduce((s, e) => s + e.debit, 0);
const credits = good.service.ledger.reduce((s, e) => s + e.credit, 0);

console.log(`proration on day 10 of 30: credit ${credit}, charge ${charge}, net ${charge - credit}`);
console.log(`sub_1 invoice: plan ${first.plan}  usage ${first.usage}  subtotal ${first.subtotal}  tax ${first.tax}  total ${first.total}`);
console.log(`total due: ${due}`);
console.log(`without keys: provider charges ${bad.provider.charges.size}  charged ${bad.provider.total()}  overcharged ${bad.provider.total() - due}`);
console.log(`with keys:    provider charges ${good.provider.charges.size}  charged ${good.provider.total()}  overcharged ${good.provider.total() - due}`);
console.log(`ledger entries ${good.service.ledger.length}  debits ${debits}  credits ${credits}  skipped on replay ${good.service.skipped}`);
if (good.provider.total() !== due || debits !== credits) process.exit(1);
