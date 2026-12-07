// Dependency model with toy numbers (not measurements). Failures are assumed independent unless a section says otherwise. No randomness.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

public static class Program
{
    const double MonthMinutes = 43200; // 30 days

    static string F6(double x) => x.ToString("F6", CultureInfo.InvariantCulture);
    static string F8(double x) => x.ToString("F8", CultureInfo.InvariantCulture);
    static string F3(double x) => x.ToString("F3", CultureInfo.InvariantCulture);

    static readonly (string Name, double A)[] Deps =
    {
        ("identity", 0.9995), ("database", 0.9995), ("payments", 0.999), ("search", 0.995), ("recommendations", 0.99),
    };

    // A soft dependency has a fallback that always works, so it drops out of the product.
    static double Availability(string[] soft)
    {
        double p = 1.0;
        foreach (var (name, a) in Deps) if (!soft.Contains(name)) p *= a;
        return p;
    }

    static readonly Dictionary<string, int> Tier = new()
    {
        ["config"] = 0, ["identity"] = 0, ["repair"] = 0, ["queue"] = 1, ["database"] = 1, ["checkout"] = 2, ["search"] = 2,
    };

    static bool Reaches(List<(string, string)> edges, string start, string target)
    {
        var seen = new HashSet<string> { start };
        var stack = new Stack<string>();
        stack.Push(start);
        while (stack.Count > 0)
        {
            var n = stack.Pop();
            if (n == target) return true;
            foreach (var (a, b) in edges)
                if (a == n && seen.Add(b)) stack.Push(b);
        }
        return false;
    }

    static string Check(List<(string, string)> edges)
    {
        var bad = edges.Where(e => Tier[e.Item2] > Tier[e.Item1]).Select(e => $"{e.Item1} (tier {Tier[e.Item1]}) -> {e.Item2} (tier {Tier[e.Item2]})").ToList();
        bool cycle = edges.Any(e => Reaches(edges, e.Item2, e.Item1));
        string detail = bad.Count > 0 ? ": " + string.Join("; ", bad) : "";
        return $"edges {edges.Count}, violations {bad.Count}{detail}, cycle {(cycle ? "yes" : "no")}";
    }

    public static void Main()
    {
        // 1. Availability bounded by hard dependencies: product of availabilities.
        var cases = new (string Label, string[] Soft)[]
        {
            ("all 5 hard", new string[0]),
            ("recommendations soft", new[] { "recommendations" }),
            ("recommendations and search soft", new[] { "recommendations", "search" }),
        };
        foreach (var (label, soft) in cases)
        {
            double a = Availability(soft);
            Console.WriteLine($"{label}: availability {F6(a)}, downtime {F3((1 - a) * MonthMinutes)} min per month");
        }
        Console.WriteLine($"weakest dependency alone: {F6(Deps.Min(d => d.A))}");

        // 2. Tier map: a service may depend only on its own tier or a lower number (tier 0 is the foundation).
        var baseEdges = new List<(string, string)>
        {
            ("identity", "config"), ("repair", "identity"), ("queue", "config"), ("database", "identity"),
            ("checkout", "database"), ("checkout", "queue"), ("search", "database"), ("checkout", "search"),
        };
        Console.WriteLine($"baseline: {Check(baseEdges)}");
        foreach (var extra in new[] { ("search", "queue"), ("database", "search"), ("identity", "database"), ("repair", "checkout") })
        {
            var edges = new List<(string, string)>(baseEdges) { extra };
            Console.WriteLine($"add {extra.Item1} -> {extra.Item2}: {Check(edges)}");
        }

        // 3. Correlated failure: two replicas, each failing alone with probability 0.0005, plus a shared cause that takes both down.
        foreach (double shared in new[] { 0, 0.0005, 0.002 })
        {
            double both = 1 - 0.0005 * 0.0005;
            double a = (1 - shared) * both;
            Console.WriteLine($"shared cause {shared.ToString(CultureInfo.InvariantCulture)}: availability {F8(a)}, downtime {F3((1 - a) * MonthMinutes)} min per month");
        }
    }
}
