// Serverless toy model with fixed toy prices (not any provider's real prices). No randomness.
using System;
using System.Collections.Generic;
using System.Globalization;

public static class Program
{
    const double PerMillion = 0.2;       // dollars per million invocations
    const double PerGbSecond = 0.00002;  // dollars per GB-second
    const double MemoryGb = 0.5;
    const double Duration = 0.1;         // seconds per invocation
    const double MonthSeconds = 2592000; // 30 days
    const double ServerPrice = 50;       // dollars per month per always-on server
    const double ServerRps = 60;         // usable requests per second per server
    const int MinServers = 2;            // redundancy floor

    static string F3(double x) => x.ToString("F3", CultureInfo.InvariantCulture);

    static readonly double PerRequest = PerMillion / 1000000 + MemoryGb * Duration * PerGbSecond;
    static double FunctionCost(double rps) => rps * MonthSeconds * PerRequest;
    static int Servers(double rps) => Math.Max(MinServers, (int)Math.Ceiling(rps / ServerRps));

    public static void Main()
    {
        // 1. Monthly cost: functions vs an always-on fleet.
        foreach (int rps in new[] { 1, 10, 30, 100, 300, 1000 })
        {
            double fn = FunctionCost(rps);
            double fleet = Servers(rps) * ServerPrice;
            Console.WriteLine($"rps {rps}: functions {F3(fn)}, fleet {F3(fleet)} ({Servers(rps)} servers), cheaper: {(fn < fleet ? "functions" : "fleet")}");
        }
        Console.WriteLine($"crossover against the 2-server floor: {F3((MinServers * ServerPrice) / (MonthSeconds * PerRequest))} rps");

        // 2. Cold starts: one instance, kept warm for 600 s after its last request, Poisson arrivals.
        const double KeepWarm = 600, Warm = 0.1, ColdExtra = 0.8;
        foreach (double rps in new[] { 0.001, 0.002, 0.005, 0.008, 0.1 })
        {
            double share = Math.Exp(-rps * KeepWarm);
            double p99 = share > 0.01 ? Warm + ColdExtra : Warm;
            Console.WriteLine($"rps {rps.ToString(CultureInfo.InvariantCulture)}: cold share {F3(share)}, p99 {F3(p99)} s, mean {F3(Warm + ColdExtra * share)} s");
        }

        // 3. Concurrency and database connections: one connection per running function vs a shared pool of 20.
        const int DbLimit = 80, Pool = 20;
        foreach (int rps in new[] { 100, 300, 1000, 2000 })
        {
            int running = (int)Math.Ceiling(rps * Duration);
            Console.WriteLine($"rps {rps}: {running} running, direct {(running <= DbLimit ? "ok" : "refused")} ({running} of {DbLimit}), pooled uses {Math.Min(running, Pool)} of {DbLimit}");
        }

        // 4. At-least-once delivery: a duplicate message charges twice unless the handler is idempotent.
        var deliveries = new (string Id, int Amount)[] { ("a", 10), ("b", 20), ("b", 20), ("c", 30) };
        int naive = 0, safe = 0;
        var seen = new HashSet<string>();
        foreach (var (id, amount) in deliveries)
        {
            naive += amount;
            if (seen.Add(id)) safe += amount;
        }
        Console.WriteLine($"deliveries {deliveries.Length}: naive total {naive}, idempotent total {safe}");
    }
}
