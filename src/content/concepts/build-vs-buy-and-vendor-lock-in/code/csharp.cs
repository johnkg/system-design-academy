// Build vs buy with fixed toy numbers (one currency unit, volume in thousands of requests), no randomness.
using System;
using System.Globalization;

public static class Program
{
    const int Months = 60;
    const long BuildUpfront = 150000, BuildFixed = 6000, BuildUnit = 1; // build: big upfront, flat run cost, small cost per unit
    const long BuySetup = 10000, BuyUnit = 5; // buy: small setup, price per unit of volume

    // Volume in month m is growth * m, so it rises by the same step every month.
    static void Cumulative(long growth, long[] build, long[] buy)
    {
        long b = BuildUpfront, s = BuySetup;
        for (int m = 1; m <= Months; m++)
        {
            long volume = growth * m;
            b += BuildFixed + BuildUnit * volume;
            s += BuyUnit * volume;
            build[m - 1] = b;
            buy[m - 1] = s;
        }
    }

    public static void Main()
    {
        var build = new long[Months];
        var buy = new long[Months];

        // 1. Crossover month: first month where cumulative buy cost is above cumulative build cost.
        foreach (long growth in new long[] { 50, 100, 200 })
        {
            Cumulative(growth, build, buy);
            int cross = 0;
            for (int m = 1; m <= Months; m++) if (buy[m - 1] > build[m - 1]) { cross = m; break; }
            string where = cross > 0 ? $"crossover month {cross}" : $"no crossover within {Months} months";
            Console.WriteLine($"growth {growth} a month: {where}; month {Months} build {build[Months - 1]}, buy {buy[Months - 1]}");
        }

        // 2. Cumulative cost over time at growth 100.
        Cumulative(100, build, buy);
        foreach (int m in new[] { 12, 24, 36, 48, 60 }) Console.WriteLine($"month {m}: build {build[m - 1]}, buy {buy[m - 1]}");

        // 3. Switching cost to another vendor, with and without a portability layer (5 vendor-specific features used).
        const long Data = 40000, PerSite = 500, Adapter = 8000, PerFeature = 4000, Skills = 10000, Parallel = 20000;
        const long LayerBuild = 15000, LayerMaintenance = 300, Features = 5;
        long layerCost = LayerBuild + LayerMaintenance * Months;
        foreach (long sites in new long[] { 60, 200 })
        {
            long common = Data + Features * PerFeature + Skills + Parallel;
            long without = common + sites * PerSite;
            long withLayer = common + Adapter;
            long saving = without - withLayer;
            double breakEven = (double)layerCost / saving;
            string verdict = breakEven > 1 ? "never pays" : "pays if a switch is more likely than that";
            Console.WriteLine($"call sites {sites}: switch without layer {without}, with layer {withLayer}, saving {saving}, layer costs {layerCost}, break-even switch probability {breakEven.ToString("F3", CultureInfo.InvariantCulture)} ({verdict})");
        }
    }
}
