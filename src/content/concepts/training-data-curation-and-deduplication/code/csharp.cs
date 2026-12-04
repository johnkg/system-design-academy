// Toy near-duplicate detection (word 3-shingles, MinHash), the banding curve, and a token budget, on fixed inputs.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

public static class Program
{
    private const int Prime = 1009;
    private const int NumHashes = 128;

    private static string F(double x, int digits) => x.ToString("F" + digits, CultureInfo.InvariantCulture);

    private static HashSet<string> Shingles(string text, int n = 3)
    {
        var words = text.Split(' ');
        var set = new HashSet<string>();
        for (var i = 0; i + n <= words.Length; i++) set.Add(string.Join(" ", words.Skip(i).Take(n)));
        return set;
    }

    private static double Jaccard(HashSet<string> a, HashSet<string> b)
    {
        var inter = a.Count(x => b.Contains(x));
        return (double)inter / (a.Count + b.Count - inter);
    }

    public static void Main()
    {
        var docs = new Dictionary<string, string>
        {
            ["A"] = "the quick brown fox jumps over the lazy dog near the river bank today",
            ["B"] = "the quick brown fox jumps over the lazy dog near the river bank tonight",
            ["C"] = "stock markets rallied on tuesday as investors weighed new inflation data",
        };
        var ids = new Dictionary<string, int>();
        var sets = new Dictionary<string, HashSet<string>>();
        foreach (var (name, text) in docs)
        {
            sets[name] = Shingles(text);
            foreach (var s in sets[name].OrderBy(x => x, StringComparer.Ordinal))
                if (!ids.ContainsKey(s)) ids[s] = ids.Count;
        }

        int[] Signature(HashSet<string> shingleSet)
        {
            var sig = new int[NumHashes];
            for (var i = 0; i < NumHashes; i++)
            {
                var a = 1 + (37 * i) % (Prime - 1);
                var b = (91 * i + 13) % Prime;
                sig[i] = shingleSet.Min(s => (a * ids[s] + b) % Prime);
            }
            return sig;
        }

        var sigs = sets.ToDictionary(kv => kv.Key, kv => Signature(kv.Value));
        foreach (var (x, y) in new[] { ("A", "B"), ("A", "C") })
        {
            var exact = Jaccard(sets[x], sets[y]);
            var same = Enumerable.Range(0, NumHashes).Count(i => sigs[x][i] == sigs[y][i]);
            Console.WriteLine($"{x} vs {y}: exact Jaccard {F(exact, 3)}, MinHash estimate with {NumHashes} hashes {F((double)same / NumHashes, 3)}");
        }

        // Probability that a pair becomes a candidate: 1 - (1 - s^b)^r with r = 450 bands of b = 20 hashes each (Lee et al.'s notation; many textbooks swap the letters).
        const int B = 20, R = 450;
        foreach (var s in new[] { 0.5, 0.7, 0.8, 0.9 })
        {
            var p = 1 - Math.Pow(1 - Math.Pow(s, B), R);
            Console.WriteLine($"similarity {F(s, 1)}: candidate probability {F(100 * p, 1)} percent");
        }

        // Token budget (illustrative numbers): duplicated share of the crawl and the passes over unique text.
        const int raw = 1000, dupPercent = 7, budget = 1500;
        var unique = raw * (100 - dupPercent) / 100;
        Console.WriteLine($"crawl {raw}B tokens, {dupPercent} percent in repeats: {unique}B unique");
        Console.WriteLine($"budget {budget}B tokens: {F((double)budget / raw, 2)} passes over raw, {F((double)budget / unique, 2)} passes over unique");

        // Mixture weights on The Pile for two domains (DoReMi paper, Table 1), applied to a 100B token budget.
        const int total = 100;
        var weights = new[] { ("Pile-CC", 0.1121, 0.6057), ("ArXiv", 0.1052, 0.0036) };
        foreach (var (name, baseline, doremi) in weights)
            Console.WriteLine($"{name}: baseline {F(total * baseline, 1)}B tokens, DoReMi {F(total * doremi, 1)}B tokens");
    }
}
