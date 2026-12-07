// Control plane outage with fixed toy numbers: 300 seconds, 100 requests per second, no randomness.
using System;

public static class Program
{
    const int Seconds = 300;
    const int Rate = 100;
    const int OutageStart = 60;
    const int OutageEnd = 180;

    static bool ControlUp(int t) => t < OutageStart || t >= OutageEnd;

    // 1. Three ways for the data plane to get its configuration.
    static int Run(string mode)
    {
        int ok = 0;
        int fetchedAt = -1000;
        for (int t = 0; t < Seconds; t++)
        {
            bool served;
            if (mode == "static") served = true; // keeps its last known configuration
            else if (mode == "perRequest") served = ControlUp(t); // asks the control plane every time
            else
            {
                if (t - fetchedAt >= 90 && ControlUp(t)) fetchedAt = t; // cache with a 90 second lifetime
                served = t - fetchedAt < 90;
            }
            if (served) ok += Rate;
        }
        return ok;
    }

    public static void Main()
    {
        int total = Seconds * Rate;
        Console.WriteLine($"outage t={OutageStart} to t={OutageEnd} of {Seconds} s, {Rate} requests per second, {total} total");
        string[,] modes = { { "static", "static stability" }, { "cache", "cache ttl 90 s" }, { "perRequest", "call per request" } };
        for (int i = 0; i < 3; i++)
        {
            int ok = Run(modes[i, 0]);
            Console.WriteLine($"{modes[i, 1]}: {ok} ok, {total - ok} failed, success {(double)ok / total:F3}");
        }

        // 2. Recovery: 1000 data plane nodes fetch the configuration; the control plane serves 100 fetches per second.
        int nodes = 1000;
        int capacity = 100;
        string[] labels = { "no jitter", "jitter over 20 s" };
        int[] spreads = { 1, 20 };
        for (int i = 0; i < 2; i++)
        {
            int peak = nodes / spreads[i];
            Console.WriteLine($"recovery, {labels[i]}: peak {peak} fetches per second, {(double)peak / capacity:F3} times capacity");
        }

        // 3. A bad configuration (version 3) pushed to 1000 nodes.
        int[] stages = { 10, 100, 1000 };
        Console.WriteLine($"bad push, all at once: {nodes} nodes affected");
        Console.WriteLine($"bad push, staged {string.Join(", ", stages)}: {stages[0]} nodes affected, push halts, rollback to version 2");
    }
}
