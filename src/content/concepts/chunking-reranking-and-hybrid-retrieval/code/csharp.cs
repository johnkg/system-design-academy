// Chunking with overlap, reciprocal rank fusion and re-ranking cost, on fixed numbers so that the output is the same every run.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

public static class Program
{
    private static string F(double x, int digits) => x.ToString("F" + digits, CultureInfo.InvariantCulture);

    // Number of chunks and total stored tokens when each chunk repeats `overlap` tokens of the previous one.
    private static (int Count, int Stored) ChunkStats(int length, int size, int overlap)
    {
        var stride = size - overlap;
        var count = length <= size ? 1 : (int)Math.Ceiling((length - size) / (double)stride) + 1;
        var lastStart = (count - 1) * stride;
        var stored = (count - 1) * size + (length - lastStart);
        return (count, stored);
    }

    private static List<KeyValuePair<string, double>> ReciprocalRankFusion(string[][] rankings, int k = 60)
    {
        var scores = new Dictionary<string, double>();
        foreach (var ranking in rankings)
            for (int i = 0; i < ranking.Length; i++)
                scores[ranking[i]] = scores.GetValueOrDefault(ranking[i]) + 1.0 / (k + i + 1);
        return scores.OrderByDescending(kv => kv.Value).ToList();
    }

    public static void Main()
    {
        foreach (var (size, overlap) in new[] { (200, 50), (200, 0), (400, 50) })
        {
            var (count, stored) = ChunkStats(2000, size, overlap);
            Console.WriteLine($"2000 tokens, chunk {size}, overlap {overlap}: {count} chunks, {stored} tokens stored ({F(100.0 * (stored - 2000) / 2000, 1)}% extra)");
        }

        var keywordList = new[] { "d1", "d2", "d3" };
        var embeddingList = new[] { "d3", "d1", "d4" };
        var fused = ReciprocalRankFusion(new[] { keywordList, embeddingList });
        Console.WriteLine("fused: " + string.Join(", ", fused.Select(kv => $"{kv.Key} {F(kv.Value, 4)}")));

        const int candidates = 100, msPerPair = 5;
        Console.WriteLine($"re-ranking {candidates} candidates one after another: {candidates * msPerPair} ms");
    }
}
