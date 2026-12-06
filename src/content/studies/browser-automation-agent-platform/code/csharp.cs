// A browser agent's step loop with its stop rules, a domain allow list checked on every hop, a credential vault that
// the model never reads from, and the cost of a task, in C#.
// Every number is an illustration, not a measurement. Money is in millionths of a dollar so the arithmetic stays exact.
using System;
using System.Collections.Generic;
using System.Linq;

public static class Program
{
    private const int MaxSteps = 10, WallSeconds = 120, RepeatLimit = 3;

    private static (string action, string page) ActionAt(string kind, int i)
    {
        // A scripted agent: the action it picks at step i and the page it sees (a short page id).
        if (kind == "happy") return (new[] { "open", "type", "click", "scroll", "click", "done" }[i], "p" + i);
        if (kind == "popup") return i == 0 ? ("open", "p0") : ("click7", "popup");
        if (kind == "scroll") return ("scroll", "s" + i);
        return ("click", "d" + i);
    }

    private static (string reason, int steps) RunLoop(string kind, int secondsPerStep)
    {
        int elapsed = 0, repeats = 0;
        string last = null;
        for (var i = 0; i < MaxSteps; i++)
        {
            var (action, page) = ActionAt(kind, i);
            var steps = i + 1;
            elapsed += secondsPerStep;
            if (action == "done") return ("finished", steps);
            var key = action + "@" + page;
            repeats = key == last ? repeats + 1 : 1;
            last = key;
            if (repeats > RepeatLimit) return ("stopped, same action on the same page", steps);
            if (elapsed >= WallSeconds) return ("stopped, wall-clock limit", steps);
        }
        return ("stopped, step budget", MaxSteps);
    }

    private static readonly string[] Allow = { "example.org", "shop.example.com" };

    // Domain allow list: the host or a subdomain of it, matched on a dot boundary, and checked on every redirect hop.
    private static bool Allowed(string host) => Allow.Any(a => host == a || host.EndsWith("." + a, StringComparison.Ordinal));

    private static readonly Dictionary<string, (string value, string bound)> Vault = new() { ["shop_password"] = ("s3cret-pass", "shop.example.com") };
    private static readonly List<string> Transcript = new();

    // Credential vault: the model writes a reference, the executor fills the real value only on a host the secret is bound to.
    private static string Fill(string reference, string host)
    {
        var (value, bound) = Vault[reference];
        var ok = host == bound;
        Transcript.Add("type {{vault:" + reference + "}} on " + host + " -> " + (ok ? "filled" : "refused, host not bound"));
        return ok ? value : null;
    }

    private static long CeilDiv(long a, long b) => (a + b - 1) / b;

    private static string Money(long micro) => "$" + (micro / 1000000) + "." + ((micro % 1000000) / 100).ToString().PadLeft(4, '0');

    public static void Main()
    {
        foreach (var (kind, secs) in new[] { ("happy", 6), ("popup", 6), ("scroll", 6), ("slow", 20) })
        {
            var (reason, steps) = RunLoop(kind, secs);
            Console.WriteLine($"{kind}: {reason} after {steps} steps");
        }

        foreach (var host in new[] { "example.org", "www.example.org", "example.org.evil.net", "notexample.org", "shop.example.com", "203.0.113.9" })
            Console.WriteLine($"{host}: {(Allowed(host) ? "allowed" : "blocked")}");
        var chain = new[] { "shop.example.com", "pay.example.org", "evil.example.net" };
        for (var hop = 1; hop <= chain.Length; hop++)
        {
            if (!Allowed(chain[hop - 1]))
            {
                Console.WriteLine($"redirect chain: blocked at hop {hop} ({chain[hop - 1]})");
                break;
            }
        }

        var typed = new[] { Fill("shop_password", "shop.example.com"), Fill("shop_password", "pay.example.org") };
        foreach (var line in Transcript) Console.WriteLine(line);
        var leaks = Transcript.Count(line => line.Contains("s3cret-pass"));
        Console.WriteLine($"values typed into pages: {typed.Count(t => t != null)}, secret values in the model transcript: {leaks}");

        // Capacity and cost. Tokens per step are the same every step, which a real history is not.
        const long Tasks = 200000, PeakTimes = 5, Steps = 25, Secs = 6, PersonPercent = 5, Wait = 120, Headroom = 25;
        var held = Steps * Secs + PersonPercent * Wait / 100;
        var busyNum = Tasks * PeakTimes * held * (100 + Headroom);
        var capacity = CeilDiv(busyNum, 86400 * 100);
        var hosts = CeilDiv(capacity * 1536, 128 * 1024);
        Console.WriteLine($"session held {held} s, capacity {capacity} sessions, {hosts} hosts");
        const long InTok = 6000, OutTok = 300, PriceIn = 3, PriceOut = 15; // tokens per step, millionths of a dollar per token
        var stepCost = InTok * PriceIn + OutTok * PriceOut;
        var hostPerTask = hosts * 24 * 250 * 10000 / Tasks; // host price 250 cents an hour, converted to millionths
        Console.WriteLine($"model cost {Money(stepCost * Steps)}, host cost {Money(hostPerTask)}, total {Money(stepCost * Steps + hostPerTask)} per task");
        Console.WriteLine($"a task that runs to the 30 step budget costs {Money(stepCost * 30 + hostPerTask)}");
    }
}
