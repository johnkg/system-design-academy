// A warm pool absorbing a burst, peak capacity from Little's law, an egress allow list with a credential broker,
// and a watchdog that kills runaway jobs, in C#.
// All numbers are an example, not measurements.
using System;
using System.Collections.Generic;
using System.Linq;

public static class Program
{
    private const int ColdMs = 1500, WarmMs = 150; // start time from a cold boot, and from a ready sandbox in the pool
    private const int IdleCentsPerDay = 47;        // cost of keeping one 1 GB sandbox ready for a day

    private static (int warm, int cold) Burst(int pool, int arrivals, int refill, int seconds)
    {
        // Each second: arrivals take ready sandboxes, the rest are cold starts, then the pool refills up to its size.
        int idle = pool, warm = 0, cold = 0;
        for (var i = 0; i < seconds; i++)
        {
            var hit = Math.Min(idle, arrivals);
            warm += hit;
            cold += arrivals - hit;
            idle = Math.Min(pool, idle - hit + refill);
        }
        return (warm, cold);
    }

    private static void Report(int pool, int refill)
    {
        var (warm, cold) = Burst(pool, 70, refill, 10);
        var total = warm + cold;
        var share = (cold * 100 + total / 2) / total;
        var avg = (warm * WarmMs + cold * ColdMs + total / 2) / total;
        Console.WriteLine($"pool {pool}, refill {refill}/s: {cold} cold of {total} starts ({share}%), average start {avg} ms, idle cost {(pool * IdleCentsPerDay + 50) / 100} dollars a day");
    }

    public static void Main()
    {
        Report(100, 40);
        Report(200, 40);
        Report(340, 40);
        Report(100, 70);

        // Little's law: busy sandboxes = starts per second x seconds per job, plus headroom.
        const int peakStarts = 70, secondsEach = 8, headroomPercent = 25;
        var busy = peakStarts * secondsEach;
        Console.WriteLine($"{peakStarts} starts/s x {secondsEach} s = {busy} busy sandboxes, capacity target {busy * (100 + headroomPercent) / 100}");

        // Egress: allow list per tenant. The value is the credential the broker adds, or "" for none.
        var allow = new Dictionary<string, string> { ["pypi.org"] = "", ["api.example.com"] = "example-api-token" };
        var sandboxEnv = new[] { "PATH", "LANG", "HOME" };
        var secretsInside = sandboxEnv.Count(name => name.Contains("TOKEN") || name.Contains("KEY"));
        var requests = new[] { "pypi.org", "api.example.com", "evil.example.net", "203.0.113.9" };
        foreach (var host in requests)
        {
            if (allow.TryGetValue(host, out var credential))
            {
                var note = credential != "" ? $"credential {credential} added by the broker" : "no credential needed";
                Console.WriteLine($"{host}: allowed, {note}");
            }
            else
            {
                Console.WriteLine($"{host}: blocked");
            }
        }
        Console.WriteLine($"secrets inside the sandbox: {secretsInside}");

        // Watchdog: limits are 10 CPU seconds (100 tenths) and 30 seconds of wall time. Rates are tenths of a CPU.
        const int cpuLimitTenths = 100, wallLimit = 30;
        var jobs = new (string name, int rate, int natural)[] { ("tight loop", 20, 60), ("slow burn", 9, 60), ("sleeper", 0, 45), ("short task", 5, 8) };
        foreach (var (name, rate, natural) in jobs)
        {
            var cpuAt = rate > 0 ? (cpuLimitTenths + rate - 1) / rate : 1000000;
            string reason; int end;
            if (natural <= cpuAt && natural <= wallLimit) { reason = "finished"; end = natural; }
            else if (cpuAt <= wallLimit) { reason = "killed, CPU limit"; end = cpuAt; }
            else { reason = "killed, wall time"; end = wallLimit; }
            Console.WriteLine($"{name}: {reason} after {end} s");
        }
        Console.WriteLine($"audit records: {jobs.Length + requests.Length}");
    }
}
