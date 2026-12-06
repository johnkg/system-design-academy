// Rate limits per IP, account and device, a breached-password check, a risk score with step-up, session revocation,
// recovery-flow limits, an alert rule and the friction against fraud trade-off, in C#.
// All numbers are an example, not measurements. This is a defensive sketch: it counts and decides, it does not log in anywhere.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

public static class Program
{
    // 1. Limits per IP, per account and per device in one 10 minute window. The first limit that is passed names the reason.
    private static readonly (string kind, int limit)[] Limits = { ("ip", 30), ("account", 5), ("device", 10) };

    private static void RunWindow(string label, List<(string ip, string account, string device)> attempts)
    {
        var counts = new Dictionary<string, Dictionary<string, int>> { ["ip"] = new(), ["account"] = new(), ["device"] = new() };
        var limited = new Dictionary<string, int> { ["ip"] = 0, ["account"] = 0, ["device"] = 0 };
        var allowed = 0;
        foreach (var attempt in attempts)
        {
            var keys = new Dictionary<string, string> { ["ip"] = attempt.ip, ["account"] = attempt.account, ["device"] = attempt.device };
            var reason = "";
            foreach (var (kind, limit) in Limits)
            {
                counts[kind].TryGetValue(keys[kind], out var current);
                var next = current + 1;
                counts[kind][keys[kind]] = next;
                if (reason == "" && next > limit) reason = kind;
            }
            if (reason == "") allowed++;
            else limited[reason]++;
        }
        Console.WriteLine($"{label}: allowed {allowed}, limited by ip {limited["ip"]}, by account {limited["account"]}, by device {limited["device"]}");
    }

    // 3. Breached-password check. Only the first 5 hex characters of the hash leave the login service, and the match is made locally.
    private static string Sha256(string text)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();
    }

    // 4. Risk score from signals, with a step-up and a block threshold.
    private static readonly Dictionary<string, int> Weights = new() { ["newDevice"] = 30, ["newCountry"] = 25, ["hostingIp"] = 20, ["manyAccountsFromIp"] = 25, ["breachedPassword"] = 30 };
    private const int StepUp = 30;
    private const int Block = 80;

    private static (int score, string action) Risk(string[] signals)
    {
        var score = signals.Sum(s => Weights[s]);
        if (score >= Block) return (score, "block and notify the user");
        return (score, score >= StepUp ? "step-up" : "allow");
    }

    // 5. Sessions: a token holds the account's session version, so one change revokes every session at once.
    private static int accountVersion = 1;
    private static readonly HashSet<string> RevokedIds = new();

    private static string Check(string id, int version)
    {
        if (RevokedIds.Contains(id)) return "revoked";
        return version == accountVersion ? "valid" : "revoked, version is old";
    }

    // 6. Recovery: at most 3 reset requests an hour for an account, a token that works once for 900 seconds, one reply for every address.
    private const int ResetTtl = 900;
    private const int MaxPerHour = 3;
    private static readonly List<int> Requests = new();
    private static readonly HashSet<string> Used = new();

    private static string RequestReset(int t, bool known)
    {
        if (!known) return "same reply, nothing sent";
        if (Requests.Count(r => t - r < 3600) >= MaxPerHour) return "same reply, refused by the limit";
        Requests.Add(t);
        return "same reply, link sent";
    }

    private static string UseLink(string id, int issuedAt, int now)
    {
        if (Used.Contains(id)) return "refused, already used";
        if (now - issuedAt > ResetTtl) return "refused, expired";
        Used.Add(id);
        return "password changed, sessions revoked, user notified";
    }

    // 8. An alert and the first steps of a playbook.
    private static string Severity(int count)
    {
        if (count < 100) return "ticket";
        return count < 1000 ? "page the on-call engineer" : "declare an incident";
    }

    public static void Main()
    {
        RunWindow("one IP tries 60 accounts", Enumerable.Range(1, 60).Select(i => ("ip-1", $"user-{i}", $"dev-{i}")).ToList());
        RunWindow("60 IPs try one account", Enumerable.Range(1, 60).Select(i => ($"ip-{i}", "user-1", $"dev-{i}")).ToList());
        RunWindow("300 IPs try 300 accounts once each", Enumerable.Range(1, 300).Select(i => ($"ip-{i}", $"user-{i}", $"dev-{i}")).ToList());

        // 2. A spread-out wave passes every per-key limit, so also watch the failure rate of the whole service against its normal rate.
        const int baselineFailPct = 8;
        foreach (var (label, total, failed) in new[] { ("normal ten minutes", 1000, 70), ("spread-out wave", 300, 285) })
        {
            var pct = 100 * failed / total;
            var verdict = pct >= 3 * baselineFailPct ? "flag a wave" : "normal";
            Console.WriteLine($"{label}: {failed} of {total} failed ({pct}%), baseline {baselineFailPct}%: {verdict}");
        }

        var breached = new Dictionary<string, HashSet<string>>();
        foreach (var pw in new[] { "password123", "letmein2020", "summer2019!" })
        {
            var h = Sha256(pw);
            if (!breached.ContainsKey(h.Substring(0, 5))) breached[h.Substring(0, 5)] = new HashSet<string>();
            breached[h.Substring(0, 5)].Add(h.Substring(5));
        }
        foreach (var pw in new[] { "password123", "correct horse battery staple" })
        {
            var h = Sha256(pw);
            var found = breached.TryGetValue(h.Substring(0, 5), out var set) && set.Contains(h.Substring(5));
            var verdict = found ? "in a breach list, ask for a new password" : "not in the list";
            Console.WriteLine($"{pw}: {verdict}");
        }

        var cases = new[]
        {
            new string[] { },
            new[] { "newDevice" },
            new[] { "newDevice", "newCountry" },
            new[] { "newDevice", "hostingIp", "manyAccountsFromIp" },
            new[] { "newDevice", "newCountry", "hostingIp", "manyAccountsFromIp" },
        };
        foreach (var signals in cases)
        {
            var (score, action) = Risk(signals);
            var joined = string.Join(", ", signals);
            Console.WriteLine($"signals [{joined}]: score {score}, {action}");
        }
        foreach (var since in new[] { 120, 600 }) // a sensitive action asks again when the last step-up is older than 300 seconds
        {
            var verdict = since > 300 ? "step-up" : "allow";
            Console.WriteLine($"change of payout account, last step-up {since} s ago: {verdict}");
        }

        Console.WriteLine($"s1 {Check("s1", 1)}, s2 {Check("s2", 1)}");
        RevokedIds.Add("s2");
        Console.WriteLine($"after the user ends s2: s1 {Check("s1", 1)}, s2 {Check("s2", 1)}");
        accountVersion += 1; // password reset
        Console.WriteLine($"after a password reset: s1 {Check("s1", 1)}, s3 {Check("s3", accountVersion)}");

        foreach (var (t, known) in new[] { (0, true), (60, true), (120, true), (180, true), (200, false) })
        {
            var who = known ? "known" : "unknown";
            Console.WriteLine($"reset request at {t} s, {who} address: {RequestReset(t, known)}");
        }
        foreach (var (id, issued, now) in new[] { ("link-1", 0, 600), ("link-1", 0, 700), ("link-2", 60, 961) })
        {
            Console.WriteLine($"{id} used at {now} s: {UseLink(id, issued, now)}");
        }

        // 7. Friction against fraud at three step-up thresholds. 5 million sign-ins, 10,000 attacker sign-ins with the right password,
        // 30 percent of accounts with MFA, 5 percent of challenged people give up.
        const long legit = 5000000;
        const long attacker = 10000;
        const long mfaPct = 30;
        const long giveUpPct = 5;
        foreach (var (threshold, legitTenths, caughtPct) in new[] { (30, 250L, 96L), (60, 40L, 85L), (90, 5L, 40L) })
        {
            var challenged = legit * legitTenths / 1000;
            var gaveUp = challenged * giveUpPct / 100;
            var exposed = attacker * (100 - mfaPct);
            var takeovers = exposed * (100 - caughtPct) / 10000;
            var stopped = exposed * caughtPct / 10000;
            var tenths = challenged * 10 / stopped;
            Console.WriteLine($"threshold {threshold}: {challenged} challenged, {gaveUp} gave up, {takeovers} takeovers, {tenths / 10}.{tenths % 10} challenged per takeover stopped");
        }

        const int flagged = 1050;
        Console.WriteLine($"{flagged} accounts flagged: {Severity(flagged)}");
        var steps = new[] { "revoke sessions and tokens", "require a password reset at next sign-in", "notify each user", "tighten the step-up threshold", "write the audit record" };
        for (var i = 0; i < steps.Length; i++)
        {
            Console.WriteLine($"playbook step {i + 1}: {steps[i]} for {flagged} accounts");
        }
    }
}
