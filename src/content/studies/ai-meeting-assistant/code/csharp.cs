// An AI meeting assistant in miniature, in C#: naming speakers, checking action item quotes, a map-reduce plan
// with its cost and missed decisions, a cost per meeting hour, and a retention sweep.
// Every number is an illustration, not a measurement. Money is in millionths of a dollar so the arithmetic stays exact.
using System;
using System.Collections.Generic;
using System.Linq;

public static class Program
{
    private const int T = 12000, P = 300, E = 100, F = 600; // transcript tokens (one hour), prompt per call, decisions and items per chunk, final output
    private const int D = 12, W = 400; // decisions in the hour, tokens of discussion behind one decision
    private const int PriceIn = 3, PriceOut = 15; // millionths of a dollar per token

    private static readonly (int Time, string Word)[] Words =
    {
        (0, "we"), (400, "ship"), (900, "friday"), (2100, "agreed"), (2600, "i"), (2800, "will"), (3000, "update"),
        (3300, "the"), (3500, "plan"), (5200, "i"), (5400, "will"), (5600, "send"), (5900, "the"), (6100, "budget"),
        (6400, "by"), (6600, "monday"),
    };

    // diarization: time ranges with anonymous labels
    private static readonly (int Start, int End, string Label)[] Turns = { (0, 2000, "S1"), (2000, 5000, "S2"), (5000, 8000, "S1") };

    // from the platform's active speaker events
    private static readonly Dictionary<string, string> Names = new() { ["S1"] = "Dana Reyes", ["S2"] = "Lee Park" };

    private static string SpeakerAt(int t)
    {
        foreach (var (start, end, label) in Turns)
        {
            if (start <= t && t < end) return Names.GetValueOrDefault(label, "Speaker ?");
        }
        return "Speaker ?";
    }

    private static string Money(int micro, int places)
    {
        var scale = (int)Math.Pow(10, 6 - places);
        return $"${micro / 1000000}.{((micro % 1000000) / scale).ToString().PadLeft(places, '0')}";
    }

    private static string Tenths(int x) => $"{x / 10}.{x % 10}";

    private static int CeilDiv(int a, int b) => (a + b - 1) / b;

    // Map-reduce plan for the hour: calls, tokens, cost and expected missed decisions (in tenths of a decision).
    private static (int Calls, int In, int Out, int Cost, int Missed) Plan(int chunk, int overlap)
    {
        var n = CeilDiv(T, chunk);
        var size = CeilDiv(T, n);
        int tin, tout, calls;
        if (n == 1)
        {
            (tin, tout, calls) = (T + P, F, 1);
        }
        else
        {
            var mapIn = T + (n - 1) * overlap + n * P;
            var mapOut = n * (size / 10 + E);
            (tin, tout, calls) = (mapIn + mapOut + P, mapOut + F, n + 1);
        }
        var cost = tin * PriceIn + tout * PriceOut;
        var longChunks = D * size * 25 / 100000; // a long chunk makes the model miss 2.5% of its decisions per 1,000 tokens
        var cut = (n - 1) * Math.Max(0, W - overlap) * D * 10 / T; // decisions cut at a boundary that the overlap does not cover
        var context = n - 1; // 0.1 decision lost per boundary to context from another chunk
        return (calls, tin, tout, cost, longChunks + cut + context);
    }

    // May capture start?
    private static string CaptureState(bool allowed, bool notice, int objections)
    {
        if (!allowed) return "do not capture";
        if (!notice) return "wait until the notice is shown";
        return objections > 0 ? "stop capture, apply the organization's rule" : "capture";
    }

    public static void Main()
    {
        // 1. Merge words with speaker ranges into named utterances.
        var utterances = new List<(string Who, List<string> Words)>();
        foreach (var (t, word) in Words)
        {
            var who = SpeakerAt(t);
            if (utterances.Count > 0 && utterances[^1].Who == who) utterances[^1].Words.Add(word);
            else utterances.Add((who, new List<string> { word }));
        }
        foreach (var (who, words) in utterances) Console.WriteLine($"{who}: {string.Join(" ", words)}");

        // 2. Keep an action item only if its quote appears in the transcript. The owner is the speaker of that quote.
        var candidates = new[] { ("update the plan", "i will update the plan"), ("send the budget", "i will send the budget by monday"), ("book the venue", "i will book the venue") };
        var kept = 0;
        foreach (var (task, quote) in candidates)
        {
            var hit = utterances.FirstOrDefault(u => string.Join(" ", u.Words).Contains(quote));
            if (hit.Who != null)
            {
                kept++;
                Console.WriteLine($"action item: {task} | owner {hit.Who} | quote \"{quote}\"");
            }
            else
            {
                Console.WriteLine($"rejected, quote not in transcript: {task}");
            }
        }
        Console.WriteLine($"{candidates.Length} candidates, {kept} kept, {candidates.Length - kept} rejected");

        // 3. Map-reduce plans.
        foreach (var (chunk, overlap) in new[] { (1000, 200), (3000, 200), (12000, 200), (2000, 400) })
        {
            var (calls, tin, tout, cost, missed) = Plan(chunk, overlap);
            Console.WriteLine($"chunks of {chunk} tokens, overlap {overlap}: {calls} calls, {tin} in, {tout} out, {Money(cost, 4)}, {Tenths(missed)} of {D} decisions missed");
        }

        // 4. Cost per meeting hour, with the summary cost from the plan above (chunks of 3000, overlap 200).
        var summary = Plan(3000, 200).Cost;
        var parts = new[] { ("speech to text", 600000), ("speaker labels", 150000), ("capture", 200000), ("storage and index", 30000), ("summaries", summary) };
        var total = parts.Sum(p => p.Item2);
        var share = (summary * 1000 + total / 2) / total;
        Console.WriteLine("cost per meeting hour: " + string.Join(", ", parts.Select(p => $"{p.Item1} {Money(p.Item2, 3)}")) + $", total {Money(total, 3)} (summaries {Tenths(share)}%)");

        // 5. Retention sweep: delete meetings older than the organization's limit unless a legal hold applies.
        const int retentionDays = 90;
        var meetings = new[] { (3, false), (45, false), (100, false), (200, true), (400, false) }; // (age in days, legal hold)
        var keep = meetings.Count(m => m.Item1 <= retentionDays || m.Item2);
        Console.WriteLine($"retention {retentionDays} days, {meetings.Count(m => m.Item2)} legal hold: kept {keep}, deleted {meetings.Length - keep}");

        // 6. May capture start?
        foreach (var (allowed, notice, objections) in new[] { (true, true, 0), (true, true, 1), (true, false, 0), (false, true, 0) })
        {
            Console.WriteLine($"policy {(allowed ? "allows" : "blocks")}, notice {(notice ? "shown" : "missing")}, {objections} objections: {CaptureState(allowed, notice, objections)}");
        }
    }
}
