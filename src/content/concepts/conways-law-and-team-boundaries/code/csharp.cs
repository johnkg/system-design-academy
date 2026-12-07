// Conway's law toy model: cross-team hand-offs for three features under two team layouts,
// and communication paths n(n-1)/2. Toy numbers, no randomness.
using System;
using System.Collections.Generic;
using System.Linq;

public static class Program
{
    static string ByLayer(string c) => c.EndsWith("-ui") ? "ui team" : c.EndsWith("-svc") ? "service team" : "data team";
    static string ByDomain(string c) => c.Split('-')[0] + " team";
    static int Paths(int n) => n * (n - 1) / 2;

    public static void Main()
    {
        var features = new List<(string Name, (string A, string B)[] Edges)>
        {
            ("promo code", new[] { ("cart-ui", "cart-svc"), ("cart-svc", "cart-data") }),
            ("regional prices", new[] { ("cat-ui", "cat-svc"), ("cat-svc", "cat-data"), ("cat-svc", "cart-svc") }),
            ("card checkout", new[] { ("cart-ui", "cart-svc"), ("cart-svc", "pay-svc"), ("pay-svc", "pay-data") }),
        };
        var layouts = new List<(string Name, Func<string, string> Owner)> { ("layer", ByLayer), ("domain", ByDomain) };

        foreach (var (layout, owner) in layouts)
        {
            int total = 0;
            foreach (var (name, edges) in features)
            {
                int handoffs = edges.Count(e => owner(e.A) != owner(e.B));
                int teams = edges.SelectMany(e => new[] { e.A, e.B }).Select(owner).Distinct().Count();
                total += handoffs;
                Console.WriteLine($"layout {layout}: {name}: {handoffs} hand-offs, {teams} teams");
            }
            Console.WriteLine($"layout {layout}: total {total} hand-offs");
        }

        foreach (int n in new[] { 5, 8, 12, 20, 60 }) Console.WriteLine($"people {n}: {Paths(n)} paths");

        // Split 20 people into t equal teams: paths inside each team plus one path per pair of teams.
        foreach (int t in new[] { 1, 2, 4 })
        {
            int size = 20 / t;
            Console.WriteLine($"20 people in {t} teams of {size}: {t * Paths(size)} inside, {Paths(t)} between, {t * Paths(size) + Paths(t)} total");
        }
    }
}
