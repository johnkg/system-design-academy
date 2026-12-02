// Majority voting over sampled answers, on fixed numbers so that the output is the same every run.
using System;
using System.Globalization;
using System.Linq;

public static class Program
{
    private static string F(double x) => x.ToString("F3", CultureInfo.InvariantCulture);

    private static double Choose(int n, int r)
    {
        double result = 1;
        for (int i = 1; i <= r; i++) result = result * (n - r + i) / i;
        return Math.Round(result);
    }

    // Chance that more than half of k independent samples are right, when there are two possible answers.
    private static double MajorityAccuracy(double p, int k)
    {
        double total = 0;
        for (int j = k / 2 + 1; j <= k; j++) total += Choose(k, j) * Math.Pow(p, j) * Math.Pow(1 - p, k - j);
        return total;
    }

    public static void Main()
    {
        // Five sampled chains of thought ended in these final answers.
        string[] answers = { "42", "42", "41", "42", "40" };
        var counts = answers.GroupBy(a => a).ToDictionary(g => g.Key, g => g.Count());
        var winner = counts.OrderByDescending(kv => kv.Value).First();
        var listing = counts.OrderByDescending(kv => kv.Key, StringComparer.Ordinal).Select(kv => $"{kv.Key} x{kv.Value}");
        Console.WriteLine($"votes: {string.Join(", ", listing)}");
        Console.WriteLine($"majority answer: {winner.Key} with {winner.Value} of {answers.Length} votes");

        foreach (var p in new[] { 0.6, 0.4 })
        {
            var row = string.Join(", ", new[] { 1, 3, 5, 9 }.Select(k => $"{k} samples {F(MajorityAccuracy(p, k))}"));
            Console.WriteLine($"each sample right with probability {p.ToString("0.0", CultureInfo.InvariantCulture)}: {row}");
        }

        const int tokensPerChain = 300;
        Console.WriteLine($"cost of 5 chains: {5 * tokensPerChain} tokens, {5}x one chain");
    }
}
