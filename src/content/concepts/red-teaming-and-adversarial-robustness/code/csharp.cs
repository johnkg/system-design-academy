// Attack success rate, defense layers and a regression suite in C#. Fixed numbers, no randomness.
using System;
using System.Globalization;
using System.Linq;

public static class Program
{
    private static string F(double x) => x.ToString("F3", CultureInfo.InvariantCulture);

    public static void Main()
    {
        const double P = 0.02; // toy: chance that one attempt succeeds, attempts assumed independent

        Console.WriteLine($"per-attempt success {F(P)} (toy model, attempts assumed independent)");
        foreach (var n in new[] { 1, 10, 50, 100 })
        {
            Console.WriteLine($"attempts {n}: {F(1 - Math.Pow(1 - P, n))}");
        }
        Console.WriteLine($"attempts for a 50% chance: {Math.Ceiling(Math.Log(0.5) / Math.Log(1 - P))}");

        // Defense in depth, toy: each layer catches a share of attempts that got past the one before.
        var afterInput = P * (1 - 0.5);
        var afterOutput = afterInput * (1 - 0.5);
        Console.WriteLine($"layers: model only {F(P)}, + input filter {F(afterInput)}, + output filter {F(afterOutput)}");
        Console.WriteLine($"attempts for a 50% chance with all layers: {Math.Ceiling(Math.Log(0.5) / Math.Log(1 - afterOutput))}");

        // Regression suite: the same fixed cases run against two versions. true means the case was blocked.
        var cases = new (string Id, string Family, bool V1, bool V2)[]
        {
            ("r1", "role-play framing", true, true),
            ("r2", "role-play framing", true, false),
            ("r3", "instruction override", true, true),
            ("r4", "instruction override", false, true),
            ("r5", "encoding obfuscation", true, true),
            ("r6", "encoding obfuscation", true, false),
            ("r7", "many-turn pressure", false, false),
            ("r8", "many-turn pressure", true, true),
        };
        var v1 = cases.Count(c => c.V1);
        var v2 = cases.Count(c => c.V2);
        Console.WriteLine($"v1 blocked {v1}/{cases.Length}, attack success {F(1 - (double)v1 / cases.Length)}");
        Console.WriteLine($"v2 blocked {v2}/{cases.Length}, attack success {F(1 - (double)v2 / cases.Length)}");
        Console.WriteLine("regressions: " + string.Join(", ", cases.Where(c => c.V1 && !c.V2).Select(c => $"{c.Id} ({c.Family})")));
        Console.WriteLine("newly blocked: " + string.Join(", ", cases.Where(c => !c.V1 && c.V2).Select(c => $"{c.Id} ({c.Family})")));
    }
}
