// Sticky vs stateless routing: toy model with made-up numbers. No randomness.
// 4 instances, 16 users. Sticky: a user is pinned to one instance that holds the session in memory.
// Stateless: the session lives in a shared store and each request goes to the next instance in turn.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

public static class Program
{
    const int Instances = 4, Users = 16, HeavyWeight = 10, InFlight = 2;
    const int AppMs = 5, StoreHopMs = 1;

    static string F3(double x) => x.ToString("F3", CultureInfo.InvariantCulture);

    // The pinned instance of user u.
    static int Home(int u) => (u * 3 + (u / 3) * 2) % Instances;

    // Run one scenario. event: none | crash0 | scalein | scalein-drain | storedown. heavy = number of heavy users (ids 0..heavy-1).
    static void Run(string mode, string ev, int heavy)
    {
        int Weight(int u) => u < heavy ? HeavyWeight : 1;
        double total = 0;
        for (int u = 0; u < Users; u++) total += Weight(u);
        int removed = ev == "crash0" ? 0 : ev.StartsWith("scalein") ? Instances - 1 : -1;
        var live = new List<int>();
        for (int i = 0; i < Instances; i++) if (i != removed) live.Add(i);
        var load = new double[Instances];
        int lost = 0;
        for (int u = 0; u < Users; u++)
        {
            int target = Home(u);
            if (target == removed)
            {
                if (mode == "sticky") lost += 1; // the session lived only in that instance's memory
                while (!live.Contains(target)) target = (target + 1) % Instances; // next live instance
            }
            if (mode == "sticky") load[target] += Weight(u);
        }
        if (mode == "stateless") foreach (var i in live) load[i] = total / live.Count;
        var shown = live.Select(i => load[i]).ToList();
        double mean = total / live.Count;
        int shutdownFail = ev == "crash0" || ev == "scalein" ? InFlight : 0;
        int outageFail = ev == "storedown" && mode == "stateless" ? (int)total : 0;
        int ms = AppMs + (mode == "stateless" ? StoreHopMs : 0);
        Console.WriteLine($"{mode} {ev} heavy {heavy}: live {live.Count}, sessions lost {lost}, requests failed {shutdownFail + outageFail}, load [{string.Join(", ", shown.Select(F3))}], skew {F3(shown.Max() / mean)}, latency {ms} ms");
    }

    public static void Main()
    {
        foreach (var mode in new[] { "sticky", "stateless" })
        {
            foreach (var heavy in new[] { 0, 4 }) Run(mode, "none", heavy);
            foreach (var ev in new[] { "crash0", "scalein", "scalein-drain", "storedown" }) Run(mode, ev, 4);
        }
    }
}
