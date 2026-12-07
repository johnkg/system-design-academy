// Event storming toy model: group domain events by the facts they touch. Invented shop, no randomness.
using System;
using System.Collections.Generic;
using System.Linq;

public static class Program
{
    static readonly (string Name, string[] Facts)[] Events =
    {
        ("Item Added to Cart", new[] { "cart", "price", "catalog" }),
        ("Cart Checked Out", new[] { "cart", "price", "catalog", "order" }),
        ("Order Placed", new[] { "order", "customer", "price" }),
        ("Stock Reserved", new[] { "stock", "warehouse", "order" }),
        ("Payment Captured", new[] { "payment", "invoice", "customer" }),
        ("Invoice Issued", new[] { "invoice", "payment", "customer" }),
        ("Order Packed", new[] { "stock", "warehouse", "shipment", "order" }),
        ("Parcel Shipped", new[] { "shipment", "address", "warehouse", "order" }),
        ("Parcel Delivered", new[] { "shipment", "address", "order" }),
        ("Return Requested", new[] { "order", "shipment", "refund" }),
        ("Refund Issued", new[] { "refund", "payment", "invoice", "customer" }),
        ("Price Changed", new[] { "price", "catalog" }),
    };

    static int Shared(string[] a, string[] b) => a.Count(fact => b.Contains(fact));

    // Two events join the same boundary when they share at least `threshold` facts (single linkage).
    static int[] Group(int threshold)
    {
        int n = Events.Length;
        var parent = Enumerable.Range(0, n).ToArray();
        int Find(int i)
        {
            if (parent[i] != i) parent[i] = Find(parent[i]);
            return parent[i];
        }
        for (int i = 0; i < n; i++)
            for (int j = i + 1; j < n; j++)
                if (Shared(Events[i].Facts, Events[j].Facts) >= threshold) parent[Find(j)] = Find(i);
        return Enumerable.Range(0, n).Select(Find).ToArray();
    }

    public static void Main()
    {
        foreach (int threshold in new[] { 1, 2, 3, 4 })
        {
            var roots = Group(threshold);
            var order = roots.Distinct().ToList();
            // A hand-off is a step in time order where the next event belongs to a different boundary.
            int handoffs = 0;
            for (int i = 0; i + 1 < Events.Length; i++) if (roots[i] != roots[i + 1]) handoffs++;
            Console.WriteLine($"threshold {threshold}: {order.Count} boundaries, {handoffs} hand-offs");
            if (threshold == 2 || threshold == 3)
            {
                for (int k = 0; k < order.Count; k++)
                {
                    var names = Enumerable.Range(0, Events.Length).Where(i => roots[i] == order[k]).Select(i => Events[i].Name);
                    Console.WriteLine($"  B{k + 1}: {string.Join(", ", names)}");
                }
            }
        }

        // The same fact can be shared by many events: count how many events touch each fact.
        var touches = new Dictionary<string, int>();
        foreach (var e in Events)
            foreach (var fact in e.Facts)
                touches[fact] = touches.GetValueOrDefault(fact) + 1;
        var busiest = touches.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key, StringComparer.Ordinal).Take(3);
        Console.WriteLine("facts touched by most events: " + string.Join(", ", busiest.Select(kv => $"{kv.Key} {kv.Value}")));
    }
}
