// A trace as spans with tokens, latency and cost, the compounding of per-step reliability and a sampled eval set, on fixed numbers so that the output is the same every run.
using System;
using System.Collections.Generic;
using System.Globalization;

public static class Program
{
    private static string F(double x, int digits) => x.ToString("F" + digits, CultureInfo.InvariantCulture);

    public static void Main()
    {
        // Prices in micro-dollars per token (illustrative).
        const int priceIn = 3, priceOut = 15;

        // name, kind, latency in ms, input tokens, output tokens
        var spans = new[]
        {
            ("retrieve_order", "retrieval", 120, 0, 0),
            ("llm_plan", "model", 900, 1800, 150),
            ("refund_tool", "tool", 200, 0, 0),
            ("llm_answer", "model", 1100, 2300, 220),
        };

        int totalMs = 0, totalCost = 0;
        var costs = new Dictionary<string, int>();
        foreach (var (name, kind, ms, tin, tout) in spans)
        {
            var cost = tin * priceIn + tout * priceOut;
            costs[name] = cost;
            totalMs += ms;
            totalCost += cost;
            Console.WriteLine($"{name} ({kind}): {ms} ms, {tin} in, {tout} out, {cost} micro-dollars");
        }
        Console.WriteLine($"run: {totalMs} ms, {totalCost} micro-dollars");
        Console.WriteLine($"llm_answer share of cost: {F(100.0 * costs["llm_answer"] / totalCost, 1)} percent");

        // Compounding, assuming every step and every run is independent.
        const double p = 0.95;
        const int n = 10, k = 8;
        var oneRun = Math.Pow(p, n);
        Console.WriteLine($"per-step {F(p, 2)}, steps {n}: one run succeeds {F(oneRun, 3)}");
        Console.WriteLine($"all {k} runs (pass^k): {F(Math.Pow(oneRun, k), 3)}");
        Console.WriteLine($"at least one of {k} (pass@k): {F(1 - Math.Pow(1 - oneRun, k), 3)}");

        // Sampling production traces into an eval set.
        const int traces = 5000, flagged = 150, randomPercent = 2;
        var randomSlice = (traces - flagged) * randomPercent / 100;
        Console.WriteLine($"candidates: {flagged} flagged + {randomSlice} random = {flagged + randomSlice}");
    }
}
