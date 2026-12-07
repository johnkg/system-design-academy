// Integration styles and temporal coupling with fixed toy numbers: no randomness.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

public static class Program
{
    static string F3(double v) => v.ToString("F3", CultureInfo.InvariantCulture);

    // The last service is down for a while. Requests arrive per minute, it processes cap per minute when up.
    static (int delayed, int peak, int maxWait, int minutes) Outage(int rate, int cap, int start, int down)
    {
        int end = start + down;
        var queue = new List<int[]>(); // FIFO of {arrival minute, count}
        int delayed = 0, peak = 0, maxWait = 0, cleared = end;
        for (int m = 0; ; m++)
        {
            queue.Add(new[] { m, rate });
            if (m < start || m >= end)
            {
                int room = cap;
                while (room > 0 && queue.Count > 0)
                {
                    int take = Math.Min(room, queue[0][1]);
                    if (m > queue[0][0]) { delayed += take; maxWait = Math.Max(maxWait, m - queue[0][0]); }
                    queue[0][1] -= take;
                    room -= take;
                    if (queue[0][1] == 0) queue.RemoveAt(0);
                }
            }
            int backlog = queue.Sum(c => c[1]);
            peak = Math.Max(peak, backlog);
            if (m >= end && backlog == 0) { cleared = m; break; }
        }
        return (delayed, peak, maxWait, cleared - end + 1);
    }

    public static void Main()
    {
        // 1. What each style couples (a rule-of-thumb rating, not a measurement).
        var styles = new[]
        {
            ("file transfer", "low", "medium", "high"),
            ("shared database", "medium", "high", "high"),
            ("sync request-response", "high", "medium", "high"),
            ("async messaging", "low", "low", "high"),
            ("event stream", "low", "low", "medium"),
        };
        foreach (var (name, time, place, data) in styles)
            Console.WriteLine($"{name}: temporal {time}, location {place}, data {data}");

        // 2. Availability of a 3-hop chain (independent services; the broker is assumed to be 0.999).
        foreach (var a in new[] { 0.99, 0.999 })
        {
            double sync = a * a * a;
            double asyncAccept = a * 0.999;
            Console.WriteLine($"service availability {F3(a)}: sync chain {F3(sync)}, async accept path {F3(asyncAccept)}");
        }

        // 3. 20 requests arrive per minute, the last service is down for 10 minutes and processes 40 per minute when up.
        int rate = 20, down = 10;
        var r = Outage(rate, 40, 10, down);
        Console.WriteLine($"sync: {rate * down} requests fail during the {down} minute outage, 0 delayed");
        Console.WriteLine($"async: 0 failed, 0 lost, {r.delayed} delayed ({rate * down} arrived during the outage), peak backlog {r.peak}");
        Console.WriteLine($"async: backlog cleared {r.minutes} minutes after recovery, longest wait {r.maxWait} minutes");

        // 4. Event notification vs event-carried state transfer: 60 reads, the address changes at second 20, the copy updates 5 seconds later.
        int reads = 60, changeAt = 20, lag = 5;
        Console.WriteLine($"notification: {reads} callbacks to the source, 0 stale reads, fails if the source is down");
        int stale = 0;
        for (int t = 0; t < reads; t++) if (t >= changeAt && t < changeAt + lag) stale++;
        Console.WriteLine($"state transfer: 0 callbacks, {stale} stale reads, still works if the source is down");

        // 5. Request-reply over messaging: reply delays in seconds against a 3 second timeout.
        int[] delays = { 1, 2, 5 };
        int got = delays.Count(d => d <= 3);
        Console.WriteLine($"request-reply: {got} of {delays.Length} matched by correlation id, {delays.Length - got} timed out");
    }
}
