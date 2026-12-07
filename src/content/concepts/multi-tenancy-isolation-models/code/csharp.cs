// Multi-tenancy: ten tenants with skewed load under three isolation models. All numbers are toy numbers.
// Load is requests per second. Capacity is provisioned at 1.6x the load it serves (rounded up).
// Silo: one stack per tenant (minimum capacity 5). Pool: one shared stack. Bridge: the biggest tenant in a silo, the rest pooled.
// Cost = capacity + 20 per stack (toy units). Latency = 50 ms / (1 - utilisation), a queueing-style toy curve.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

int[] loads = { 60, 10, 10, 5, 5, 4, 3, 1, 1, 1 };
const int stackCost = 20;
int Cap(int load) => (load * 16 + 9) / 10;

List<(int[] Members, int Cap)> GroupsFor(string model)
{
    int[] everyone = Enumerable.Range(0, loads.Length).ToArray();
    if (model == "silo") return everyone.Select(i => (new[] { i }, Math.Max(5, Cap(loads[i])))).ToList();
    if (model == "pool") return new() { (everyone, Cap(loads.Sum())) };
    return new() { (new[] { 0 }, Cap(loads[0])), (everyone.Skip(1).ToArray(), Cap(loads.Skip(1).Sum())) };
}

double Latency(double load, int capacity)
{
    double u = load / capacity;
    return u >= 1 ? double.PositiveInfinity : 50 / (1 - u);
}

string Fmt(double ms) => double.IsPositiveInfinity(ms) ? "overloaded" : ms.ToString("F1", CultureInfo.InvariantCulture) + " ms";

// noisy tenant offers mult times its load; with a quota it is admitted at most 1.5x its normal load
(int Cost, int Stacks, double Worst, double Own, double Rejected) Simulate(string model, int noisy, int mult, bool quota)
{
    var groups = GroupsFor(model);
    var admitted = new double[loads.Length];
    for (int i = 0; i < loads.Length; i++)
    {
        double offered = i == noisy ? loads[i] * mult : loads[i];
        admitted[i] = quota ? Math.Min(offered, loads[i] * 1.5) : offered;
    }
    double rejected = loads[noisy] * mult - admitted[noisy];
    var lat = groups.Select(g => Latency(g.Members.Sum(i => admitted[i]), g.Cap)).ToList();
    int GroupOf(int i) => groups.FindIndex(g => g.Members.Contains(i));
    double worst = Enumerable.Range(0, loads.Length).Where(i => i != noisy).Max(i => lat[GroupOf(i)]);
    return (groups.Sum(g => g.Cap) + stackCost * groups.Count, groups.Count, worst, lat[GroupOf(noisy)], rejected);
}

// Rows per tenant in the shared tables: 10 per unit of load. A query that forgets the tenant filter returns
// every row in the database it runs against: only that tenant's rows in a silo, the whole pool otherwise.
(int Returned, int Foreign) ListInvoices(string model, int caller, bool filtered)
{
    var members = GroupsFor(model).First(g => g.Members.Contains(caller)).Members;
    var visible = filtered ? new[] { caller } : members;
    int returned = visible.Sum(i => loads[i] * 10);
    return (returned, returned - loads[caller] * 10);
}

string[] models = { "silo", "pool", "bridge" };
foreach (var model in models)
{
    var s = Simulate(model, 0, 1, false);
    Console.WriteLine($"{model}: cost {s.Cost}, stacks {s.Stacks}, cost per tenant {((double)s.Cost / loads.Length).ToString("F1", CultureInfo.InvariantCulture)}");
}
foreach (var (label, noisy, mult) in new[] { ("T2 x5", 1, 5), ("T1 x2", 0, 2) })
    foreach (var quota in new[] { false, true })
        foreach (var model in models)
        {
            var s = Simulate(model, noisy, mult, quota);
            Console.WriteLine($"{label} quota {(quota ? "on" : "off")} {model}: others worst {Fmt(s.Worst)}, noisy own {Fmt(s.Own)}, rejected {s.Rejected.ToString(CultureInfo.InvariantCulture)}");
        }
foreach (var model in models)
{
    var miss = ListInvoices(model, 9, false);
    var ok = ListInvoices(model, 9, true);
    Console.WriteLine($"{model}: T10 without tenant filter gets {miss.Returned} rows, {miss.Foreign} belong to others; with filter {ok.Returned} rows, {ok.Foreign} foreign");
}
