// A sharded counter, a write buffer and a HyperLogLog in C#, all on deterministic data so the output is the same every run.
// Part 1 spreads one hot key over sub-counters, part 2 buffers increments before they reach the store,
// part 3 counts unique viewers with a small HyperLogLog, part 4 sizes the shards (the same arithmetic as the estimator).
using System.Globalization;
using System.Linq;
using System.Text;

const int ShardCapacity = 35000; // increments per second one store shard handles at about 70% busy (illustrative)

// Part 1: one hot key, written 10,000 times, on 1 counter and on 8 sub-counters
static void Spread(int increments, int subCounters)
{
    var rng = new Rng(42);
    var shards = new int[subCounters]; // each sub-counter lives on its own shard
    for (int i = 0; i < increments; i++) shards[rng.Next(subCounters)]++;
    Console.WriteLine($"{subCounters} sub-counters: busiest {shards.Max()}, quietest {shards.Min()}, sum read from all shards {shards.Sum()}");
}

Spread(10000, 1);
Spread(10000, 8);

// Part 2: 4 app servers buffer increments in memory and flush every 500
const int Servers = 4, FlushEvery = 500, Increments = 10300;
var buffers = new int[Servers];
int storeWrites = 0;
for (int i = 0; i < Increments; i++)
{
    int s = i % Servers;
    buffers[s]++;
    if (buffers[s] == FlushEvery) // one write carries 500 increments
    {
        storeWrites++;
        buffers[s] = 0;
    }
}
Console.WriteLine($"buffered: {Increments} increments became {storeWrites} store writes, {buffers.Sum()} still in memory");

// Part 3: unique viewers with HyperLogLog, 1024 registers
var regionA = new int[Hll.M];
var regionB = new int[Hll.M];
int views = 0;
for (int viewer = 0; viewer < 4000; viewer++) // region A: viewers 0 to 3999, each watches 4 times
{
    for (int k = 0; k < 4; k++) { Hll.Add(regionA, $"viewer-{viewer}"); views++; }
}
for (int viewer = 2000; viewer < 5000; viewer++) // region B: viewers 2000 to 4999, so 2000 viewers are in both
{
    for (int k = 0; k < 4; k++) { Hll.Add(regionB, $"viewer-{viewer}"); views++; }
}
int est = Hll.Estimate(Hll.Merge(regionA, regionB));
double errorPct = (est - 5000) / 5000.0 * 100;
Console.WriteLine($"views counted: {views}, true unique viewers: 5000, HyperLogLog estimate: {est} ({errorPct.ToString("F1", CultureInfo.InvariantCulture)}%)");
Console.WriteLine($"adding the two regions' estimates gives {Hll.Estimate(regionA) + Hll.Estimate(regionB)}, merging the registers gives {est}");

// Part 4: shards for 1,000,000 increments a second when one post gets 20% of them
const int Rps = 1000000, HotShare = 20;
int hot = Rps * HotShare / 100;
Console.WriteLine($"hot key {hot}/s needs {(hot + ShardCapacity - 1) / ShardCapacity} sub-counters, all traffic needs {(Rps + ShardCapacity - 1) / ShardCapacity} shards");

class Rng(long seed)
{
    private const long Mod = 2147483647, Mult = 16807; // a tiny deterministic random number generator (minstd), the same in every language
    private long _state = seed;

    public int Next(int n) // an integer from 0 to n - 1
    {
        _state = _state * Mult % Mod;
        return (int)(_state % n);
    }
}

static class Hll
{
    public const int P = 10, M = 1024;

    // FNV-1a, then the murmur3 finalizer to mix the bits
    static uint Hash32(string text)
    {
        uint h = 2166136261;
        foreach (byte b in Encoding.ASCII.GetBytes(text)) h = (h ^ b) * 16777619;
        h ^= h >> 16;
        h *= 0x85EBCA6B;
        h ^= h >> 13;
        h *= 0xC2B2AE35;
        h ^= h >> 16;
        return h;
    }

    public static void Add(int[] registers, string text)
    {
        uint h = Hash32(text);
        int index = (int)(h >> (32 - P)); // the top 10 bits pick a register
        uint rest = h & ((1u << (32 - P)) - 1); // the other 22 bits give the run of leading zeros
        int rank = 1;
        while (rank <= 32 - P && ((rest >> (32 - P - rank)) & 1) == 0) rank++;
        registers[index] = Math.Max(registers[index], rank);
    }

    public static int Estimate(int[] registers)
    {
        double alpha = 0.7213 / (1 + 1.079 / M);
        double total = 0;
        foreach (int r in registers) total += Math.Pow(2, -r);
        return (int)Math.Floor(alpha * M * M / total + 0.5);
    }

    public static int[] Merge(int[] a, int[] b) => a.Zip(b, Math.Max).ToArray();
}
