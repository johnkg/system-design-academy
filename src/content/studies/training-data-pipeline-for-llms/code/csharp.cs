// A document funnel with cost per token, MinHash banding odds and a lineage lookup, in C#.
// The keep rates and costs are an example, not measurements. Everything is integer arithmetic or rounded to thousandths,
// so every language prints the same numbers.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

const long StartDocs = 10_000_000, TokensPerDoc = 800;
var stages = new (string Name, long Keep, long Cost)[] { // name, percent kept, dollars per million documents entering the stage
    ("extract text", 80, 40),
    ("language and quality", 40, 15),
    ("PII, license and exclusions", 90, 20),
    ("exact duplicates", 75, 3),
    ("near duplicates", 70, 50),
    ("decontamination", 99, 6),
};
string N(long x) => x.ToString("N0", CultureInfo.InvariantCulture);

long docs = StartDocs, totalMicro = 0;
Console.WriteLine($"documents in: {N(docs)}");
foreach (var (name, keep, cost) in stages)
{
    long micro = docs * cost; // millionths of a dollar
    totalMicro += micro;
    docs = docs * keep / 100;
    Console.WriteLine($"{name}: keeps {keep}%, {N(docs)} documents left, cost ${N(micro / 1_000_000)}");
}
long tokens = docs * TokensPerDoc;
Console.WriteLine($"output: {N(docs)} documents, {N(tokens)} tokens, total cost ${N(totalMicro / 1_000_000)}");
Console.WriteLine($"cost per billion tokens: ${N(totalMicro * 1000 / tokens)}");
Console.WriteLine($"near-duplicate stage run first on every document: ${N(StartDocs * 50 / 1_000_000)}");

// MinHash LSH: a pair is compared only if all rows of at least one band match.
double CandidateOdds(double s, int bands, int rows) => 1 - Math.Pow(1 - Math.Pow(s, rows), bands);

foreach (var (bands, rows) in new[] { (16, 8), (32, 4) })
{
    var cells = new List<string>();
    foreach (int k in new[] { 50, 60, 70, 80, 90 })
    {
        long v = (long)Math.Floor(CandidateOdds(k / 100.0, bands, rows) * 1000 + 0.5);
        cells.Add($"{(k / 100.0).ToString("F1", CultureInfo.InvariantCulture)} -> {v / 1000}.{(v % 1000).ToString("D3")}");
    }
    Console.WriteLine($"{bands} bands x {rows} rows ({bands * rows} hashes), chance a pair becomes a candidate: {string.Join(", ", cells)}");
}

// Dataset version id: a hash of the exact inputs and settings.
string Fnv1a(string text)
{
    uint h = 0x811C9DC5;
    foreach (char c in text)
    {
        h ^= (uint)c;
        h = unchecked(h * 0x01000193);
    }
    return h.ToString("x8");
}

Console.WriteLine("dataset version id: " + Fnv1a("snapshot=2026-03;minhash=16x8;exclude=v12;decon=v4"));
Console.WriteLine("same settings again: " + Fnv1a("snapshot=2026-03;minhash=16x8;exclude=v12;decon=v4"));
Console.WriteLine("exclusion list v13: " + Fnv1a("snapshot=2026-03;minhash=16x8;exclude=v13;decon=v4"));

// Lineage: which dataset versions contain a shard, and which models were trained on them.
var versions = new Dictionary<string, string[]>
{
    ["v1"] = new[] { "s0", "s1", "s2", "s3" },
    ["v2"] = new[] { "s0", "s1", "s3", "s4" },
    ["v3"] = new[] { "s0", "s1", "s4", "s5" },
};
var models = new[] { ("base-1", "v1"), ("base-2", "v2"), ("chat-2", "v3") };
foreach (var shard in new[] { "s2", "s4" })
{
    var found = versions.Where(kv => kv.Value.Contains(shard)).Select(kv => kv.Key).ToList();
    var trained = models.Where(m => found.Contains(m.Item2)).Select(m => m.Item1);
    Console.WriteLine($"takedown hits shard {shard}: in {string.Join(", ", found)}; models: {string.Join(", ", trained)}");
}
