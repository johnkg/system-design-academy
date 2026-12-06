// Renewing subscriptions in C#:
// proration, tax lines, and a renewal job that crashes and re-runs. With idempotency keys the replay never charges twice.
using System;
using System.Collections.Generic;
using System.Linq;

const int PeriodDays = 30;
const string CrashAfter = "sub_2"; // the job dies right after this charge succeeded, before it saved the result

static (Provider, BillingService) TwoRuns(Sub[] subs, bool keyed)
{
    var provider = new Provider();
    var service = new BillingService(provider, keyed, subs);
    try { service.RunJob(CrashAfter); } catch (CrashException) { } // first run crashes
    service.RunJob(null); // the scheduler re-runs the whole job
    return (provider, service);
}

// Switching from a 3000 plan to a 6000 plan on day 10 of 30: credit the unused old days, charge the remaining new days.
long daysLeft = PeriodDays - 10;
long credit = Calc.Share(3000, daysLeft, PeriodDays);
long charge = Calc.Share(6000, daysLeft, PeriodDays);

var subs = new[]
{
    new Sub("sub_1", 6000, 120, 10),
    new Sub("sub_2", 3000, 0, 10),
    new Sub("sub_3", 3000, 50, 10),
};

long due = subs.Sum(s => Calc.InvoiceFor(s).Total);
var first = Calc.InvoiceFor(subs[0]);
var (badProvider, _) = TwoRuns(subs, false);
var (goodProvider, goodService) = TwoRuns(subs, true);
long debits = goodService.Ledger.Sum(e => e.Debit);
long credits = goodService.Ledger.Sum(e => e.Credit);

Console.WriteLine($"proration on day 10 of 30: credit {credit}, charge {charge}, net {charge - credit}");
Console.WriteLine($"sub_1 invoice: plan {first.Plan}  usage {first.Usage}  subtotal {first.Subtotal}  tax {first.Tax}  total {first.Total}");
Console.WriteLine($"total due: {due}");
Console.WriteLine($"without keys: provider charges {badProvider.Charges.Count}  charged {badProvider.Total()}  overcharged {badProvider.Total() - due}");
Console.WriteLine($"with keys:    provider charges {goodProvider.Charges.Count}  charged {goodProvider.Total()}  overcharged {goodProvider.Total() - due}");
Console.WriteLine($"ledger entries {goodService.Ledger.Count}  debits {debits}  credits {credits}  skipped on replay {goodService.Skipped}");
if (goodProvider.Total() != due || debits != credits) Environment.Exit(1);

static class Calc
{
    public const string Period = "2027-01";
    public const int TaxPercent = 8;

    // Whole-number money (cents) and integer division with half-up rounding, so every language agrees to the cent.
    public static long Share(long cents, long num, long den) => (cents * num * 2 + den) / (den * 2);

    public static Invoice InvoiceFor(Sub sub)
    {
        long usage = sub.Units * sub.Unit;
        long subtotal = sub.Plan + usage;
        long tax = Share(subtotal, TaxPercent, 100);
        return new Invoice { Plan = sub.Plan, Usage = usage, Subtotal = subtotal, Tax = tax, Total = subtotal + tax };
    }
}

class CrashException : Exception { }

record Sub(string Id, long Plan, long Units, long Unit);
record Entry(string Account, long Debit, long Credit);

class Invoice
{
    public long Plan, Usage, Subtotal, Tax, Total;
    public string State = "charging";
}

// A pretend payment provider that remembers the key of every charge, like providers that support idempotency keys, such as Stripe, do.
class Provider
{
    public Dictionary<string, long> Charges = new();
    public void Charge(string key, long cents) { if (!Charges.ContainsKey(key)) Charges[key] = cents; }
    public long Total() => Charges.Values.Sum();
}

class BillingService
{
    readonly Provider provider;
    readonly bool keyed;
    readonly Sub[] subs;
    int calls;
    readonly Dictionary<string, Invoice> invoices = new();
    public List<Entry> Ledger = new();
    public int Skipped;

    public BillingService(Provider provider, bool keyed, Sub[] subs) { this.provider = provider; this.keyed = keyed; this.subs = subs; }

    void Renew(Sub sub, bool crashHere)
    {
        calls++;
        // Keyed: one key per subscription and period, the same on every run. Unkeyed: every attempt looks new.
        string key = keyed ? $"{sub.Id}:{Calc.Period}" : $"run-{calls}";
        invoices.TryGetValue(key, out var inv);
        if (inv != null && inv.State == "paid") { Skipped++; return; } // already done in an earlier run
        if (inv == null)
        {
            inv = Calc.InvoiceFor(sub); // saved BEFORE the charge below
            invoices[key] = inv;
        }
        provider.Charge(key, inv.Total);
        if (crashHere) throw new CrashException(); // dies before saving the result
        inv.State = "paid";
        Post(inv);
    }

    // three entries that balance: money due from the provider until settlement, our revenue, and tax owed to the government
    void Post(Invoice inv)
    {
        Ledger.Add(new Entry("receivable", inv.Total, 0));
        Ledger.Add(new Entry("revenue", 0, inv.Subtotal));
        Ledger.Add(new Entry("tax_payable", 0, inv.Tax));
    }

    public void RunJob(string? crashAt)
    {
        foreach (var sub in subs) Renew(sub, sub.Id == crashAt);
    }
}
