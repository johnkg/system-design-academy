// Top-k routing for a mixture-of-experts layer, on fixed scores so that the output is the same every run.
using System;
using System.Globalization;
using System.Linq;

public static class Program
{
    private static string F(double x) => x.ToString("F3", CultureInfo.InvariantCulture);

    private static (int[] Order, double[] Weights) TopKWeights(double[] scores, int k)
    {
        var order = Enumerable.Range(0, scores.Length).OrderByDescending(i => scores[i]).Take(k).ToArray(); // the k highest scores
        var exps = order.Select(i => Math.Exp(scores[i])).ToArray(); // softmax over only the chosen scores
        var total = exps.Sum();
        return (order, exps.Select(e => e / total).ToArray());
    }

    public static void Main()
    {
        double[] scores = { 2.0, 1.0, 0.1, -1.0 };
        const int k = 2;
        var (chosen, weights) = TopKWeights(scores, k);
        Console.WriteLine("token 1 goes to " + string.Join(", ", chosen.Select((i, n) => $"expert {i} (weight {F(weights[n])})")));

        double[][] batch = { // router scores for 8 tokens and 4 experts
            new[] { 2.0, 1.0, 0.1, -1.0 }, new[] { 1.5, 0.2, 1.1, -0.5 }, new[] { 0.3, 2.2, 0.1, 0.0 }, new[] { 1.8, 0.9, -0.2, 0.4 },
            new[] { 2.4, -0.3, 0.5, 0.1 }, new[] { 0.2, 0.1, 1.9, 1.4 }, new[] { 1.1, 1.0, 0.9, 0.8 }, new[] { 2.0, 0.4, 0.3, 1.2 },
        };
        var load = new int[4];
        foreach (var row in batch)
            foreach (var i in TopKWeights(row, k).Order) load[i]++;
        Console.WriteLine("load per expert: " + string.Join(", ", load));

        foreach (var capacityFactor in new[] { 1.0, 1.5 })
        {
            var capacity = (int)Math.Floor(batch.Length * k / (double)load.Length * capacityFactor); // slots per expert
            var dropped = load.Sum(n => Math.Max(0, n - capacity));
            Console.WriteLine($"capacity factor {capacityFactor.ToString("F1", CultureInfo.InvariantCulture)}: {capacity} slots per expert, {dropped} routed tokens dropped");
        }
    }
}
