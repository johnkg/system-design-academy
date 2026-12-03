// Two-stage budget, recall of the best item and in-batch negatives with a logQ correction, on fixed numbers so that the output is the same every run.
using System;
using System.Globalization;
using System.Linq;

public static class Program
{
    private static string F(double x, int digits) => x.ToString("F" + digits, CultureInfo.InvariantCulture);

    private static readonly double[][] Q = { new[] { 1.0, 0.0 }, new[] { 0.8, 0.6 }, new[] { 0.0, 1.0 }, new[] { 0.6, 0.8 } };
    private static readonly double[][] P = { new[] { 0.9, 0.1 }, new[] { 0.7, 0.5 }, new[] { 0.1, 0.9 }, new[] { 0.5, 0.7 } };
    private static readonly double[] Pop = { 0.4, 0.3, 0.2, 0.1 }; // chance that each item is sampled into a batch

    private static double Dot(double[] a, double[] b) => a.Zip(b, (x, y) => x * y).Sum();

    private static double MeanLoss(bool correct)
    {
        int b = Q.Length;
        double total = 0;
        for (int i = 0; i < b; i++)
        {
            var logits = Enumerable.Range(0, b).Select(j => Dot(Q[i], P[j]) - (correct ? Math.Log(Pop[j]) : 0.0)).ToArray();
            double denom = logits.Sum(z => Math.Exp(z));
            total += -Math.Log(Math.Exp(logits[i]) / denom);
        }
        return total / b;
    }

    public static void Main()
    {
        const long catalog = 10000000;
        const int costUs = 50;          // illustrative ranker cost per item, in microseconds
        const double annRecall = 0.95;  // assumed chance that the index returns an item it should
        const double meanRank = 150.0;  // assumed: the best item's rank under the towers is exponential with this mean
        const double userTowerMs = 3.0;
        const double annMs = 5.0;

        Console.WriteLine($"score every item: {catalog} items x {costUs} us = {F(catalog * costUs / 1e6, 1)} s");
        foreach (var k in new[] { 100, 500, 2000 })
        {
            double rankerMs = k * costUs / 1000.0;
            double totalMs = userTowerMs + annMs + rankerMs;
            double tower = 1 - Math.Exp(-k / meanRank);
            Console.WriteLine($"K={k}: ranker {F(rankerMs, 1)} ms, total {F(totalMs, 1)} ms, tower recall {F(tower * 100, 1)}%, best item kept {F(tower * annRecall * 100, 1)}%");
        }

        // In-batch negatives: a batch of B user and item pairs gives a B x B score matrix.
        int b = Q.Length;
        Console.WriteLine($"batch {b}: {b * b} scored pairs, {b - 1} negatives per user");
        Console.WriteLine("diagonal scores: " + string.Join(", ", Enumerable.Range(0, b).Select(i => F(Dot(Q[i], P[i]), 2))));
        Console.WriteLine($"in-batch loss {F(MeanLoss(false), 3)}, with logQ correction {F(MeanLoss(true), 3)}");
    }
}
