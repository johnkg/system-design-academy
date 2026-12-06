// InfoNCE on a fixed tiny similarity matrix, with in-batch negatives, a temperature and a batch size sweep. Same numbers every run.
using System;
using System.Globalization;
using System.Linq;

public static class Program
{
    private static string F(double x, int digits) => x.ToString("F" + digits, CultureInfo.InvariantCulture);

    // cross entropy of picking the positive out of the row: -log softmax(row / temperature)[positive]
    private static double RowLoss(double[] row, int positive, double temperature)
    {
        var exps = row.Select(s => Math.Exp(s / temperature)).ToArray();
        return -Math.Log(exps[positive] / exps.Sum());
    }

    private static double BatchLoss(double[][] matrix, double temperature) =>
        matrix.Select((row, i) => RowLoss(row, i, temperature)).Average();

    public static void Main()
    {
        // Cosine similarity of 4 queries (rows) with 4 passages (columns). The positive for query i is passage i.
        double[][] s =
        {
            new[] { 0.80, 0.30, 0.10, 0.20 },
            new[] { 0.25, 0.70, 0.60, 0.15 }, // passage 2 is a hard negative for query 1
            new[] { 0.05, 0.35, 0.75, 0.30 },
            new[] { 0.20, 0.10, 0.40, 0.65 },
        };
        var n = s.Length;

        for (var i = 0; i < n; i++)
            Console.WriteLine($"query {i}: loss {F(RowLoss(s[i], i, 0.1), 3)} at temperature 0.1");

        foreach (var temperature in new[] { 0.05, 0.1, 0.5, 1.0 })
            Console.WriteLine($"mean loss at temperature {F(temperature, 2)}: {F(BatchLoss(s, temperature), 3)}");
        Console.WriteLine($"loss of a model that cannot tell passages apart, log N: {F(Math.Log(n), 3)}");

        // Symmetric version: average the loss over rows (query to passage) and columns (passage to query).
        var transposed = Enumerable.Range(0, n).Select(i => s.Select(row => row[i]).ToArray()).ToArray();
        var symmetric = (BatchLoss(s, 0.1) + BatchLoss(transposed, 0.1)) / 2;
        Console.WriteLine($"symmetric loss at temperature 0.1: {F(symmetric, 3)}");

        // Batch size: positive similarity 0.8, every in-batch negative 0.3, temperature 0.1.
        foreach (var batch in new[] { 2, 8, 32, 128 })
        {
            var row = new[] { 0.8 }.Concat(Enumerable.Repeat(0.3, batch - 1)).ToArray();
            var loss = RowLoss(row, 0, 0.1);
            Console.WriteLine($"batch {batch}: loss {F(loss, 3)}, probability on positive {F(Math.Exp(-loss), 3)}, log N {F(Math.Log(batch), 3)}");
        }

        // One hard negative at 0.6 in a batch of 32.
        var hardRow = new[] { 0.8, 0.6 }.Concat(Enumerable.Repeat(0.3, 30)).ToArray();
        Console.WriteLine($"batch 32 with one hard negative at 0.6: loss {F(RowLoss(hardRow, 0, 0.1), 3)}");
    }
}
