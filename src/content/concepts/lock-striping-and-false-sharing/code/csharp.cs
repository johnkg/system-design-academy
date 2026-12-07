// Lock striping and false sharing: fixed calculations, no real threads and no clock, so every run prints the same numbers.
// We never measure speed. We count how many operations would have to wait for each other (same stripe, same cache line).
// Look for: more stripes cut collisions but never to zero; sharded counters remove shared writes but make reads a combine step;
// padding removes false sharing; locking stripes in a fixed order removes the deadlock pairs.
using System;
using System.Collections.Generic;
using System.Linq;

public static class Program
{
    const int K = 24; // keyed operations, one per key "user:1" .. "user:24"

    // A small, fixed string hash so every language agrees on it (a real map uses a stronger one).
    static int Hash(string s)
    {
        int h = 7;
        foreach (var ch in s) h = (h * 31 + ch) % 1000003;
        return h;
    }

    static int StripeOf(string key, int stripes) => Hash(key) % stripes;

    static string Hundredths(int n) => $"{n / 100}.{(n % 100):D2}";

    static (int, int) First((string, string) t, bool sorted)
    {
        int a = StripeOf(t.Item1, 8), b = StripeOf(t.Item2, 8);
        return sorted ? (Math.Min(a, b), Math.Max(a, b)) : (a, b);
    }

    public static void Main()
    {
        var keys = Enumerable.Range(1, K).Select(i => $"user:{i}").ToArray();

        Console.WriteLine("== 1. One lock vs N stripes: 24 operations on 24 different keys arrive together");
        foreach (var stripes in new[] { 1, 2, 4, 8, 16 })
        {
            var load = new int[stripes];
            foreach (var k in keys) load[StripeOf(k, stripes)]++;
            int busiest = load.Max();
            int pairs = 0;
            foreach (var c in load) pairs += c * (c - 1) / 2;
            int speedup = K * 100 / busiest;
            Console.WriteLine($"stripes={stripes,-3} busiest={busiest,-3} colliding pairs={pairs,-4} best-case speedup={Hundredths(speedup)}x");
        }
        var load8 = new int[8];
        foreach (var k in keys) load8[StripeOf(k, 8)]++;
        Console.WriteLine("loads with 8 stripes: " + string.Join(",", load8));
        Console.WriteLine("get/put on one key takes 1 lock; size() over 8 stripes takes 8 locks, in index order 0..7");

        Console.WriteLine("== 2. Counter: 8 threads x 1000 increments");
        const int T = 8, N = 1000;
        int shared = 0, sharedWrites = 0;
        for (int t = 0; t < T; t++) for (int n = 0; n < N; n++) { shared++; sharedWrites++; }
        Console.WriteLine($"one shared cell: writes to the shared cell={sharedWrites} total={shared}");
        var cells = new int[T];
        int ownWrites = 0;
        for (int t = 0; t < T; t++) for (int n = 0; n < N; n++) { cells[t]++; ownWrites++; }
        int combined = 0, combineReads = 0;
        foreach (var c in cells) { combined += c; combineReads++; }
        Console.WriteLine($"per-thread cells: writes to a shared cell=0 own-cell writes={ownWrites} combine reads={combineReads} total={combined}");

        Console.WriteLine("== 3. False sharing: 8 threads each own one 8-byte counter, cache line = 64 bytes");
        const int Line = 64;
        foreach (var stride in new[] { 8, 16, 32, 64 })
        {
            var onLine = new Dictionary<int, int>();
            for (int t = 0; t < T; t++)
            {
                int line = t * stride / Line;
                onLine[line] = onLine.GetValueOrDefault(line) + 1;
            }
            int sharing = 0, invalidations = 0;
            foreach (var c in onLine.Values) if (c > 1) { sharing += c; invalidations += c * N * (c - 1); }
            Console.WriteLine($"stride={stride,-3} bytes: lines used={onLine.Count} threads sharing a line={sharing} worst-case invalidations={invalidations}");
        }

        Console.WriteLine("== 4. Transfers lock two stripes (8 stripes): lock order and deadlock");
        var transfers = new (string, string)[] { ("user:1", "user:2"), ("user:2", "user:1"), ("user:3", "user:9"), ("user:9", "user:3"), ("user:4", "user:5"), ("user:5", "user:6"), ("user:7", "user:8"), ("user:8", "user:7") };
        int sameStripe = 0;
        foreach (var t in transfers) if (StripeOf(t.Item1, 8) == StripeOf(t.Item2, 8)) sameStripe++;
        foreach (var sorted in new[] { false, true })
        {
            int bad = 0;
            for (int i = 0; i < transfers.Length; i++)
                for (int j = i + 1; j < transfers.Length; j++)
                {
                    var (a1, a2) = First(transfers[i], sorted);
                    var (b1, b2) = First(transfers[j], sorted);
                    if (a1 != a2 && a1 == b2 && a2 == b1) bad++;
                }
            Console.WriteLine($"{(sorted ? "ascending stripe order" : "argument order        ")}: deadlock-prone pairs={bad}");
        }
        Console.WriteLine($"transfers whose two keys share one stripe={sameStripe}");
    }
}
