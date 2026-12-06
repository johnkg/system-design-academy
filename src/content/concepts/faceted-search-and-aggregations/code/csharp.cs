// Facet counts over columnar field values with filter bitsets, multi-select semantics and a per-shard top-k merge, on a fixed catalog.
using System;
using System.Collections.Generic;
using System.Linq;

public static class Program
{
    private static readonly string[] Brand = { "acme", "acme", "acme", "bolt", "bolt", "bolt", "bolt", "core", "core", "core", "acme", "bolt" };
    private static readonly string[] Color = { "black", "white", "black", "black", "red", "white", "black", "red", "white", "black", "red", "black" };
    private static readonly string[] Fields = { "brand", "color" };
    private static int N => Brand.Length;

    private static string[] Column(string field) => field == "brand" ? Brand : Color;

    // A filter is a bitset over document ids. It does not score, so it can be cached and reused.
    private static int[] FilterBits(string[] column, string value) => column.Select(v => v == value ? 1 : 0).ToArray();

    private static int[] AndBits(IEnumerable<int[]> masks)
    {
        var bits = Enumerable.Repeat(1, N).ToArray();
        foreach (var m in masks) bits = bits.Select((a, i) => a & m[i]).ToArray();
        return bits;
    }

    // Walk the column (doc values) once and count the values of documents whose bit is set.
    private static Dictionary<string, int> CountFacet(string[] column, int[] bits, IEnumerable<int> rows = null)
    {
        var counts = new Dictionary<string, int>();
        foreach (var i in rows ?? Enumerable.Range(0, N))
            if (bits[i] == 1) counts[column[i]] = counts.GetValueOrDefault(column[i]) + 1;
        return counts;
    }

    private static List<KeyValuePair<string, int>> Ranked(Dictionary<string, int> counts) =>
        counts.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key, StringComparer.Ordinal).ToList();

    private static string Fmt(Dictionary<string, int> counts) => string.Join(" ", Ranked(counts).Select(kv => $"{kv.Key}={kv.Value}"));

    private static void Run(List<KeyValuePair<string, string>> filters)
    {
        var masks = filters.ToDictionary(f => f.Key, f => FilterBits(Column(f.Key), f.Value));
        var hits = AndBits(masks.Values);
        Console.WriteLine($"filters {string.Join(" ", filters.Select(f => $"{f.Key}={f.Value}"))} -> {hits.Sum()} of {N} match");
        foreach (var field in Fields)
        {
            var naive = CountFacet(Column(field), hits);
            // Multi-select: leave this facet's own filter out of the bits used to count it.
            var others = AndBits(masks.Where(m => m.Key != field).Select(m => m.Value));
            var multi = CountFacet(Column(field), others);
            Console.WriteLine($"  {field} facet over result: {Fmt(naive)}");
            Console.WriteLine($"  {field} facet multi-select: {Fmt(multi)}");
        }
    }

    private static Dictionary<string, int> MergedTopK(int shards, int k)
    {
        var merged = new Dictionary<string, int>();
        var all = Enumerable.Repeat(1, N).ToArray();
        for (var s = 0; s < shards; s++)
        {
            var rows = Enumerable.Range(0, N).Where(i => i % shards == s).ToList();
            foreach (var kv in Ranked(CountFacet(Brand, all, rows)).Take(k))
                merged[kv.Key] = merged.GetValueOrDefault(kv.Key) + kv.Value;
        }
        return merged;
    }

    public static void Main()
    {
        Run(new List<KeyValuePair<string, string>> { new("color", "black") });
        Run(new List<KeyValuePair<string, string>> { new("color", "black"), new("brand", "bolt") });
        Console.WriteLine($"brand exact: {Fmt(CountFacet(Brand, Enumerable.Repeat(1, N).ToArray()))}");
        foreach (var k in new[] { 1, 2 }) Console.WriteLine($"3 shards, top-{k} per shard: {Fmt(MergedTopK(3, k))}");
    }
}
