// Reliability scores from repeated trials, grader order, a cost budget and a release gate, in C#.
// All numbers are an example, not measurements.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

public static class Program
{
    private const int Trials = 5;

    private static long Comb(int n, int k)
    {
        if (k > n) return 0;
        long r = 1;
        for (var i = 1; i <= k; i++) r = r * (n - k + i) / i;
        return r;
    }

    // Chance that k trials drawn from the n that were run are all successes: C(c, k) / C(n, k).
    private static double PassHat(int c, int n, int k) => (double)Comb(c, k) / Comb(n, k);

    // Chance that at least one of k trials succeeds.
    private static double PassAt(int c, int n, int k) => 1 - (double)Comb(n - c, k) / Comb(n, k);

    private static string F3(double x) => x.ToString("F3", CultureInfo.InvariantCulture);

    public static void Main()
    {
        // Successes out of 5 trials for each task in a small example suite.
        var counts = new List<int> { 5, 4, 5, 1, 0, 5, 4, 5 };
        foreach (var k in new[] { 1, 3, 5 })
        {
            var hat = counts.Sum(c => PassHat(c, Trials, k)) / counts.Count;
            var at = counts.Sum(c => PassAt(c, Trials, k)) / counts.Count;
            Console.WriteLine($"k={k}: pass^k {F3(hat)}, pass@k {F3(at)}");
        }

        // Flaky or broken: a task that always fails is a broken task or a clear agent gap, a mixed one needs a look.
        var stablePass = counts.Count(c => c == Trials);
        var stableFail = counts.Count(c => c == 0);
        var mixed = counts.Count - stablePass - stableFail;
        Console.WriteLine($"stable pass {stablePass}, stable fail {stableFail}, mixed {mixed}");

        // Graders: the cheap programmatic check runs first, the judge only sees runs that passed it.
        const int judgeCents = 3, passScore = 4; // judge score out of 5
        var runs = new List<(string, bool, int)> { ("a", true, 5), ("b", true, 3), ("c", false, 0), ("d", true, 4), ("e", false, 0), ("f", true, 5) };
        var judged = runs.Where(r => r.Item2).ToList();
        var passed = judged.Count(r => r.Item3 >= passScore);
        Console.WriteLine($"{runs.Count} runs, {judged.Count} judged, {passed} passed, judge cost {judged.Count * judgeCents} cents instead of {runs.Count * judgeCents}");

        // Budget: stop starting runs once the next one would go over the budget.
        const int runCents = 24, budgetCents = 1000, planned = 50;
        var started = Math.Min(planned, budgetCents / runCents);
        Console.WriteLine($"budget {budgetCents} cents: {started} of {planned} runs started, {planned - started} not run, spent {started * runCents} cents");

        // Release gate: block when the candidate passes fewer runs than the baseline minus a margin.
        const int baseline = 480, candidate = 462, margin = 12, total = 600;
        var verdict = candidate < baseline - margin ? "block" : "allow";
        Console.WriteLine($"baseline {baseline}/{total}, candidate {candidate}/{total}, margin {margin}: {verdict}");
    }
}
