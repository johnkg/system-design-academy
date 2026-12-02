// Memory retrieval score, reflection trigger and an illustrative retry model, on fixed numbers so that the output is the same every run.
using System;
using System.Globalization;
using System.Linq;

public static class Program
{
    private static string F(double x, int digits) => x.ToString("F" + digits, CultureInfo.InvariantCulture);

    private const double Decay = 0.995; // recency decay per hour since a memory was last used

    // Each memory: what happened, hours since last used, importance 1 to 10, relevance to the current question 0 to 1.
    private static readonly (string Text, int Hours, int Importance, double Relevance)[] Memories =
    {
        ("had breakfast", 2, 2, 0.10),
        ("asked Maria on a date", 48, 8, 0.70),
        ("argued with Tom about the project", 200, 6, 0.65),
    };

    private static double Score(int hours, int importance, double relevance) => Math.Pow(Decay, hours) + importance / 10.0 + relevance;

    public static void Main()
    {
        var ranked = Memories.OrderByDescending(m => Score(m.Hours, m.Importance, m.Relevance)).ToArray();
        foreach (var m in ranked)
            Console.WriteLine($"{m.Text}: recency {F(Math.Pow(Decay, m.Hours), 3)}, score {F(Score(m.Hours, m.Importance, m.Relevance), 3)}");
        Console.WriteLine("in the prompt: " + string.Join(", ", ranked.Take(2).Select(m => m.Text)));

        // Reflect when the importance of recent events adds up to the threshold.
        const int threshold = 150;
        int[] cycle = { 8, 3, 5, 9, 2, 7 };
        int events = 0, total = 0;
        for (int i = 0; i < cycle.Length * 10; i++)
        {
            events++;
            total += cycle[i % cycle.Length];
            if (total >= threshold) break;
        }
        Console.WriteLine($"reflection after {events} events (importance sum {total})");

        // Illustrative toy model, not from the Reflexion paper: a task that succeeds 50 percent of the time, retried with and without notes that are assumed to raise the chance by 15 points per failure.
        foreach (var attempts in new[] { 1, 2, 3 })
        {
            var plain = 1 - Math.Pow(0.5, attempts);
            double chanceAllFail = 1.0, p = 0.5;
            for (int i = 0; i < attempts; i++)
            {
                chanceAllFail *= 1 - p;
                p = Math.Min(1.0, p + 0.15);
            }
            Console.WriteLine($"{attempts} attempts: {F(plain, 3)} without notes, {F(1 - chanceAllFail, 3)} with notes");
        }
    }
}
