// A first-token latency budget for three retrieval designs, and a citation check with a threshold, in C#.
// All times are milliseconds. The numbers are an example budget, not measurements.
using System;
using System.Collections.Generic;
using System.Linq;

public static class Program
{
    private const int Rewrite = 150, Index = 120, Fetch = 400, Rerank = 80, FirstToken = 350;
    private const int Budget = 1000;

    // search the index, then fetch pages, one after the other
    private static int Sequential() => Rewrite + Index + Fetch + Rerank + FirstToken;

    // index and live fetch run together, the answer waits for the slower one
    private static int Parallel() => Rewrite + Math.Max(Index, Fetch) + Rerank + FirstToken;

    // start on the index results, and let the slow live page join the answer later
    private static int Streamed() => Rewrite + Index + Rerank + FirstToken;

    private static void Report(string name, int ms)
    {
        var verdict = $"{Math.Abs(ms - Budget)} ms {(ms > Budget ? "over" : "under")} the {Budget} ms budget";
        Console.WriteLine($"{name}: first token after {ms} ms, {verdict}");
    }

    private static readonly Dictionary<int, string> Passages = new()
    {
        [1] = "eiffel tower 330 metres tall completed 1889 paris",
        [2] = "tower repainted every seven years 60 tonnes paint",
    };

    private static readonly (string Text, int Id)[] Claims =
    {
        ("eiffel tower 330 metres tall", 1),
        ("completed 1889", 1),
        ("painted twenty tonnes", 2),
        ("tower repainted seven paris", 2),
    };

    // the share of a claim's terms that appear in the passage it cites (a toy stand-in for a verifier model)
    private static int Support(string claim, int passageId)
    {
        var words = new HashSet<string>(Passages[passageId].Split(' '));
        var terms = claim.Split(' ');
        return 100 * terms.Count(t => words.Contains(t)) / terms.Length;
    }

    public static void Main()
    {
        Report("sequential retrieval", Sequential());
        Report("parallel retrieval", Parallel());
        Report("stream, slow page joins late", Streamed());

        var scores = Claims.Select(c => Support(c.Text, c.Id)).ToArray();
        for (var i = 0; i < scores.Length; i++)
            Console.WriteLine($"claim {i + 1} cites [{Claims[i].Id}]: {scores[i]} percent of its terms are in the passage");

        foreach (var threshold in new[] { 60, 80 })
        {
            var dropped = new List<string>();
            for (var i = 0; i < scores.Length; i++) if (scores[i] < threshold) dropped.Add((i + 1).ToString());
            Console.WriteLine($"threshold {threshold}: kept {Claims.Length - dropped.Count} of {Claims.Length} claims, dropped claims: {string.Join(", ", dropped)}");
        }
    }
}
