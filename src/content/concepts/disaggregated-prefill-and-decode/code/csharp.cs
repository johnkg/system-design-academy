// A toy model of colocated against split prefill and decode serving. All constants are illustrative, not measurements.
using System;
using System.Globalization;

public static class Program
{
    private const double PrefillTokensPerS = 10000.0; // compute-bound prefill speed of one GPU
    private const double StepMs = 25.0;               // one decode step, memory-bandwidth-bound, for a batch
    private const double Batch = 16.0;                // requests sharing a decode step
    private const double KvMbPerToken = 0.8;          // KV cache size per prompt token
    private const double LinkGbPerS = 25.0;           // assumed link between prefill and decode GPUs

    private static string F(double x, int digits) => x.ToString("F" + digits, CultureInfo.InvariantCulture);

    private static (double, double, double, double, double, double, double, int) Model(double prompt, double out_, int gpus, double sloMs)
    {
        var prefillMs = prompt / PrefillTokensPerS * 1000;
        var transferMs = prompt * KvMbPerToken / LinkGbPerS;
        var coloTtft = prefillMs + StepMs / 2;
        var splitTtft = prefillMs + transferMs;
        var capacity = 1 / (prefillMs / 1000 + out_ * StepMs / 1000 / Batch);
        var sloLimit = (1 - StepMs / sloMs) / (prefillMs / 1000);
        var coloGpu = Math.Min(capacity, sloLimit);
        var prefillCap = 1000 / prefillMs;
        var decodeCap = Batch * 1000 / (out_ * StepMs);
        double best = -1.0;
        int bestP = 1;
        for (int p = 1; p < gpus; p++)
        {
            var v = Math.Min(p * prefillCap, (gpus - p) * decodeCap);
            if (v > best + 1e-9) { best = v; bestP = p; }
        }
        return (prefillMs, transferMs, coloTtft, splitTtft, capacity, coloGpu, best, bestP);
    }

    public static void Main()
    {
        foreach (var slo in new[] { 30.0, 40.0 })
        {
            var (pre, tr, ct, st, cap, cg, splitTotal, p) = Model(512, 64, 8, slo);
            Console.WriteLine($"TPOT target {F(slo, 0)} ms, 512 prompt tokens, 64 output tokens, 8 GPUs");
            Console.WriteLine($"  prefill {F(pre, 1)} ms, KV transfer {F(tr, 1)} ms, TTFT colocated {F(ct, 1)} ms, split {F(st, 1)} ms");
            Console.WriteLine($"  colocated goodput {F(cg, 2)} per GPU, {F(cg * 8, 1)} total, split {p} prefill + {8 - p} decode GPUs, {F(splitTotal, 1)} total");
        }

        // Colocated TPOT at full load: decode steps lose the share of time spent on prefill.
        var (pre0, _, _, _, cap0, _, _, _) = Model(512, 64, 8, 30.0);
        Console.WriteLine($"colocated TPOT at full load {F(StepMs / (1 - cap0 * pre0 / 1000), 1)} ms against {F(StepMs, 1)} ms split");

        // Figures from the DistServe paper: per-GPU rates 5.6 (prefill only) and 10 (decode only), colocated 1.6.
        var system = Math.Min(2 * 5.6, 1 * 10.0);
        Console.WriteLine($"2 prefill + 1 decode GPUs serve {F(system, 1)} req/s, {F(system / 3, 2)} per GPU, {F(system / 3 / 1.6, 1)}x the colocated 1.6");

        // KV cache of one 512 token request on OPT-66B is about 1.13 GB (DistServe); at 10 requests per second:
        var gbPerS = 1.13 * 10;
        Console.WriteLine($"{F(gbPerS, 1)} GB per second, {F(gbPerS * 8, 1)} Gbps");
    }
}
