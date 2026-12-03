// Memory and cost of attention versus a fixed recurrent state in a toy model, plus a tiny linear-attention state. Fixed numbers, same output every run.
using System;
using System.Globalization;
using System.Linq;

public static class Program
{
    private static string F(double x, int digits) => x.ToString("F" + digits, CultureInfo.InvariantCulture);

    private static double[] Store((double[] Key, double Value)[] pairs)
    {
        var s = new double[] { 0.0, 0.0 };
        foreach (var (k, v) in pairs)
        {
            s[0] += k[0] * v;
            s[1] += k[1] * v;
        }
        return s;
    }

    private static double Read(double[] s, double[] q) => q[0] * s[0] + q[1] * s[1];

    public static void Main()
    {
        const long layers = 32, kvHeads = 8, headDim = 128, bytes = 2;
        const long qHeads = 32;
        const long stateValuesPerLayer = 131072; // assumed: 4096 channels x expansion 2 x state size 16
        const long n = 32768;

        var kvPerToken = 2 * layers * kvHeads * headDim * bytes;
        var kvTotal = kvPerToken * n;
        var stateBytes = layers * stateValuesPerLayer * bytes;
        Console.WriteLine($"KV cache per token: {kvPerToken} bytes");
        Console.WriteLine($"KV cache at {n} tokens: {F(kvTotal / Math.Pow(2, 30), 1)} GiB");
        Console.WriteLine($"fixed state: {stateBytes} bytes = {F(stateBytes / Math.Pow(2, 20), 1)} MiB");
        Console.WriteLine($"cache equals state at {stateBytes / kvPerToken} tokens");

        // Sequence mixing work for one generated token: 4 FLOPs per key per head dimension, against 4 FLOPs per state value.
        var attentionFlops = 4 * qHeads * headDim * n * layers;
        var stateFlops = 4 * stateValuesPerLayer * layers;
        Console.WriteLine($"mixing work per token: attention {attentionFlops}, state {stateFlops}, ratio {F((double)attentionFlops / stateFlops, 1)}x");

        // Exact recall bound: 15 bits per arbitrary token (vocabulary 32768), 1 percent of state bits usable.
        var usableBits = stateBytes * 8 * 1 / 100;
        Console.WriteLine($"exact recall bound: {usableBits / 15} tokens");

        // A 2 dimensional linear-attention state S = sum of key * value.
        var keys = new[] { new[] { 1.0, 0.0 }, new[] { 0.0, 1.0 }, new[] { 0.6, 0.8 } };
        var values = new[] { 1.0, 2.0, 3.0 };
        foreach (var count in new[] { 2, 3 })
        {
            var s = Store(keys.Take(count).Select((k, i) => (k, values[i])).ToArray());
            var reads = string.Join(", ", keys.Take(count).Select(q => F(Read(s, q), 1)));
            Console.WriteLine($"{count} pairs stored, reads: {reads}");
        }
    }
}
