// A policy check on tool and arguments, an idempotency store, short-lived tokens, a rate and spend cap, a kill switch
// and the size of the approval queue, in C#.
// All numbers are an example, not measurements.
using System;
using System.Collections.Generic;

public static class Program
{
    private const int AutoRefundMax = 50; // dollars a refund can be without a human

    // 1. Policy: the default is deny. A rule can look at the tool, an argument and where the data in the context came from.
    private static string Decide(string tool, int amount, bool untrustedContext)
    {
        if (tool == "read_order") return "allow";
        if (tool == "refund") return amount <= AutoRefundMax ? "allow" : "hold";
        if (tool == "send_email") return untrustedContext ? "hold" : "allow";
        return "deny"; // no rule for this tool
    }

    // 2. Idempotency: the first result is stored under the key, and a retry gets it back without calling the tool.
    private static readonly Dictionary<string, int> Store = new();
    private static int refundsMade = 0;

    private static string Refund(string key, int amount)
    {
        if (Store.TryGetValue(key, out var first)) return first == amount ? "replayed" : "refused, key used with other arguments";
        refundsMade++;
        Store[key] = amount;
        return "executed";
    }

    // 4. A hijacked agent tries a 200 dollar refund over and over, at 20 attempts a minute, until the kill switch is used.
    private static (int executed, int held, int capRefused, int rateRejected, int money) Attack(int rate, int cap, int amount, int threshold, int attempts, int minutes)
    {
        var perMinute = Math.Min(attempts, rate);
        var allowed = perMinute * minutes;
        var rateRejected = (attempts - perMinute) * minutes;
        if (amount > threshold) return (0, allowed, 0, rateRejected, 0);
        var executed = Math.Min(allowed, cap / amount);
        return (executed, 0, allowed - executed, rateRejected, executed * amount);
    }

    private static void Report(string label, int rate, int cap, int threshold, int minutes)
    {
        var (executed, held, capRefused, rateRejected, money) = Attack(rate, cap, 200, threshold, 20, minutes);
        Console.WriteLine($"{label}: executed {executed}, held {held}, refused by cap {capRefused}, refused by rate {rateRejected}, money moved {money} dollars");
    }

    public static void Main()
    {
        var calls = new (string tool, int amount, bool untrusted)[] { ("read_order", 0, true), ("refund", 30, false), ("refund", 120, false), ("send_email", 0, true), ("send_email", 0, false), ("delete_customer", 0, false) };
        foreach (var (tool, amount, untrusted) in calls)
        {
            Console.WriteLine($"{tool} amount {amount} untrusted context {untrusted.ToString().ToLower()}: {Decide(tool, amount, untrusted)}");
        }

        foreach (var (key, amount) in new[] { ("run7-step3", 120), ("run7-step3", 120), ("run7-step3", 2000) })
        {
            Console.WriteLine($"refund {key} {amount}: {Refund(key, amount)}");
        }
        Console.WriteLine($"refunds made: {refundsMade}");

        // 3. A scoped token that lives 300 seconds.
        const int ttl = 300, issuedAt = 0;
        foreach (var now in new[] { 200, 301 })
        {
            Console.WriteLine($"token used at {now} s: {(now - issuedAt <= ttl ? "valid" : "expired")}");
        }

        Report("rate 60, cap 5000, threshold 500, kill after 10 min", 60, 5000, 500, 10);
        Report("rate 60, cap 20000, threshold 500, kill after 10 min", 60, 20000, 500, 10);
        Report("rate 60, cap 20000, threshold 500, kill after 1 min", 60, 20000, 500, 1);
        Report("rate 60, cap 5000, threshold 100, kill after 10 min", 60, 5000, 100, 10);
        Report("rate 5, cap 5000, threshold 100, kill after 10 min", 5, 5000, 100, 10);

        // 5. Size of the approval queue.
        const int callsPerDay = 100000 * 12;
        foreach (var perMille in new[] { 5, 20 }) // tenths of a percent: 0.5 and 2.0
        {
            var held = callsPerDay * perMille / 1000;
            var hoursX100 = held * 90 * 100 / 3600; // review hours, in hundredths
            var reviewers = (hoursX100 * 10 + 48 * 100 - 1) / (48 * 100); // 4.8 productive hours is 48 tenths
            Console.WriteLine($"{perMille / 10}.{perMille % 10}% held: {held} reviews a day, {hoursX100 / 100} hours, {reviewers} reviewers");
        }

        // 6. Kill switch: a flag the gateway reads on every call.
        var killed = new HashSet<string>();
        foreach (var step in new[] { "call", "kill agent-17", "call" })
        {
            if (step.StartsWith("kill"))
            {
                killed.Add(step.Split(' ')[1]);
                Console.WriteLine("kill switch set for agent-17");
            }
            else
            {
                Console.WriteLine($"agent-17 call: {(killed.Contains("agent-17") ? "refused, agent disabled" : "checked by policy")}");
            }
        }
    }
}
