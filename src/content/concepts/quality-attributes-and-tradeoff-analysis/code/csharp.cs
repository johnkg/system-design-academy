// Quality attributes and trade-off analysis: weighted scoring of three candidate designs. All numbers are toy examples.
// Look for: the winner changes when the weights change, and in the "Even" weights it flips after only 4 points move from cost to modifiability.
using System;
using System.Linq;

public static class Program
{
    // Attributes in order: latency, availability, modifiability, cost, security, operability.
    // Scores 1 to 10, higher is better for the user of the design (so a high cost score means cheap).
    static readonly (string Name, int[] Scores)[] Designs =
    {
        ("Single deployable", new[] { 8, 4, 5, 9, 6, 9 }),
        ("Services and events", new[] { 5, 9, 9, 3, 6, 4 }),
        ("Replicated and cached", new[] { 9, 8, 5, 5, 7, 6 }),
    };

    // Weights are whole points that add up to 100.
    static readonly (string Name, int[] Weights)[] Scenarios =
    {
        ("Flash sale", new[] { 35, 30, 5, 10, 10, 10 }),
        ("Lean startup", new[] { 10, 10, 15, 35, 10, 20 }),
        ("Fast-changing product", new[] { 5, 15, 45, 5, 10, 20 }),
        ("Even", new[] { 17, 17, 17, 17, 16, 16 }),
    };

    // Totals stay in whole numbers (score times points) and are divided by 100 only when printed.
    static int[] Totals(int[] weights) =>
        Designs.Select(d => d.Scores.Select((s, i) => s * weights[i]).Sum()).ToArray();

    static (int[] T, string Winner, double Margin) Rank(int[] weights)
    {
        var t = Totals(weights);
        var order = Enumerable.Range(0, t.Length).OrderByDescending(i => t[i]).ToArray();
        return (t, Designs[order[0]].Name, (t[order[0]] - t[order[1]]) / 100.0);
    }

    static string Show(int n) => (n / 100.0).ToString("F3");

    static string Cells(int[] t) =>
        string.Join(" | ", Designs.Select((d, i) => $"{d.Name} {Show(t[i])}"));

    public static void Main()
    {
        foreach (var (name, weights) in Scenarios)
        {
            var (t, winner, margin) = Rank(weights);
            Console.WriteLine($"{name}: {Cells(t)} | winner {winner} by {margin:F3}");
        }

        // Sensitivity: take the "Even" weights and move k points from cost to modifiability.
        var even = Scenarios[3].Weights;
        int first = -1;
        string baseWinner = Rank(even).Winner;
        for (int k = 0; k <= 6; k++)
        {
            var w = (int[])even.Clone();
            w[3] -= k;
            w[2] += k;
            var (t, winner, margin) = Rank(w);
            if (first < 0 && winner != baseWinner) first = k;
            Console.WriteLine($"Even, move {k} points from cost to modifiability: {Cells(t)} | winner {winner} by {margin:F3}");
        }
        Console.WriteLine($"Winner changes from {baseWinner} after {first} points.");
    }
}
