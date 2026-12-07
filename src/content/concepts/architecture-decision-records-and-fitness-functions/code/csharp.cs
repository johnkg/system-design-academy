// Architecture fitness function: a dependency graph with layer rules, checked on every change.
// Look for: which added edges each rule rejects, and how violations pile up over 12 weeks with and without the check.
// Modules sit in rings. A module may depend on its own ring or a lower one (rule "layer"), and no edge may sit on a cycle (rule "cycle").
// The numbers are toy values chosen to show the mechanics, not measurements.
using System;
using System.Collections.Generic;
using System.Linq;

public static class Program
{
    static readonly Dictionary<string, int> Ring = new()
    {
        ["orders_api"] = 3, ["admin_ui"] = 3, ["sql_store"] = 3, ["mail_client"] = 3,
        ["checkout"] = 2, ["reporting"] = 2, ["order"] = 1, ["pricing"] = 1,
    };
    static readonly (string, string)[] Base =
    {
        ("orders_api", "checkout"), ("admin_ui", "reporting"), ("checkout", "order"), ("checkout", "pricing"),
        ("reporting", "order"), ("pricing", "order"), ("sql_store", "order"), ("mail_client", "order"),
    };
    // One proposed change per week: a new dependency from -> to.
    static readonly (string, string)[] Weekly =
    {
        ("orders_api", "order"), ("pricing", "sql_store"), ("admin_ui", "checkout"), ("checkout", "orders_api"),
        ("reporting", "pricing"), ("order", "pricing"), ("mail_client", "pricing"), ("order", "mail_client"),
        ("sql_store", "pricing"), ("reporting", "sql_store"), ("checkout", "reporting"), ("pricing", "checkout"),
    };

    static bool Reaches(List<(string, string)> edges, string start, string target)
    {
        var seen = new HashSet<string> { start };
        var todo = new Stack<string>();
        todo.Push(start);
        while (todo.Count > 0)
        {
            var n = todo.Pop();
            if (n == target) return true;
            foreach (var (a, b) in edges)
                if (a == n && seen.Add(b)) todo.Push(b);
        }
        return false;
    }

    // The rules an edge breaks, judged against all edges present.
    static List<string> Broken(List<(string, string)> edges, (string, string) edge)
    {
        var (a, b) = edge;
        var r = new List<string>();
        if (Ring[b] > Ring[a]) r.Add("layer");
        if (Reaches(edges, b, a)) r.Add("cycle");
        return r;
    }

    static int Violations(List<(string, string)> edges) => edges.Count(e => Broken(edges, e).Count > 0);

    public static void Main()
    {
        var baseEdges = Base.ToList();
        Console.WriteLine($"baseline: {baseEdges.Count} edges, {Violations(baseEdges)} violations");
        var probes = new[] { ("pricing", "sql_store"), ("order", "pricing"), ("checkout", "orders_api"), ("orders_api", "order") };
        foreach (var e in probes)
        {
            var withIt = baseEdges.Append(e).ToList();
            var b = Broken(withIt, e);
            Console.WriteLine($"add {e.Item1} -> {e.Item2}: breaks [{(b.Count == 0 ? "nothing" : string.Join(", ", b))}], graph violations {Violations(withIt)}");
        }

        var modes = new (string, string[])[]
        {
            ("no check", new string[0]), ("layer rule", new[] { "layer" }), ("layer + cycle rules", new[] { "layer", "cycle" }),
        };
        foreach (var (name, rules) in modes)
        {
            var edges = Base.ToList();
            int blocked = 0;
            var series = new List<int>();
            foreach (var e in Weekly)
            {
                var trial = edges.Append(e).ToList();
                if (Broken(trial, e).Any(r => rules.Contains(r))) blocked++; // the check fails the change, so the edge never merges
                else edges = trial;
                series.Add(Violations(edges));
            }
            Console.WriteLine($"{name}: violations by week {string.Join(" ", series)}; blocked {blocked}; edges {edges.Count}");
        }
    }
}
