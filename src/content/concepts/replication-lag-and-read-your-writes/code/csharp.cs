// A primary, one lagging replica and a router, simulated in 100 ms steps with fixed numbers so that the output is the same every run.
using System;
using System.Collections.Generic;
using System.Globalization;

public static class Program
{
    private const int Steps = 900;          // 90 seconds
    private const int Apply = 10;           // records the replica applies per step (100 per second)
    private const int BytesPerRecord = 200; // illustrative size of one log record
    private const int ReadsPerStep = 10;    // one read by the user who just wrote, nine by other users
    private const int MaxLagMs = 1000;      // lag-aware routing skips a replica that is more than this far behind

    private static string F(double x, int digits) => x.ToString("F" + digits, CultureInfo.InvariantCulture);

    private static int WritesIn(int step) => step >= 300 && step < 400 ? 15 : 8; // a 10 second burst of 150 records per second on top of 80

    public static void Main()
    {
        string[] modes = { "replica only", "lag aware 1000 ms", "session token" };
        var stale = new Dictionary<string, int>();
        var primary = new Dictionary<string, int>();
        foreach (var m in modes) { stale[m] = 0; primary[m] = 0; }
        int lsn = 0;     // position of the primary log
        int applied = 0; // position the replica has applied
        int peakBacklog = 0, peakLagMs = 0, behindSteps = 0, caughtUpAt = 0;

        for (int step = 0; step < Steps; step++)
        {
            int token = lsn; // the user's last write is the newest record
            applied = Math.Min(lsn, applied + Apply);
            int backlog = lsn - applied;
            int lagMs = backlog * 100 / Apply; // time the replica needs to clear its backlog
            if (backlog > 0)
            {
                behindSteps++;
                caughtUpAt = step + 1;
            }
            peakBacklog = Math.Max(peakBacklog, backlog);
            peakLagMs = Math.Max(peakLagMs, lagMs);

            if (applied < token) stale["replica only"]++;
            if (lagMs > MaxLagMs) primary["lag aware 1000 ms"]++;
            else if (applied < token) stale["lag aware 1000 ms"]++;
            if (applied < token) primary["session token"]++;
            lsn += WritesIn(step);
        }

        Console.WriteLine($"peak backlog {peakBacklog} records = {peakBacklog * BytesPerRecord} bytes, peak lag {F(peakLagMs / 1000.0, 1)} s");
        Console.WriteLine($"replica behind in {behindSteps} of {Steps} steps, caught up at {F(caughtUpAt / 10.0, 1)} s");
        foreach (var m in modes)
        {
            var stalePct = 100.0 * stale[m] / Steps;
            var primaryPct = 100.0 * primary[m] / (Steps * ReadsPerStep);
            Console.WriteLine($"{m}: stale {stale[m]} of {Steps} own-write reads ({F(stalePct, 1)}%), primary serves {F(primaryPct, 1)}% of all reads");
        }
    }
}
