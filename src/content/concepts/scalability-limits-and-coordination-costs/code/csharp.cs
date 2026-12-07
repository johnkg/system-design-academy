// Universal scalability law toy model with fixed example parameters (not a measurement of any system). No randomness.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

public static class Program
{
    const double Sigma = 0.05;   // contention: share of work that is serialised
    const double Kappa = 0.001;  // coherency: cost of pairwise coordination
    const double Base = 1000;    // requests per second on one node (example)

    static string F3(double x) => x.ToString("F3", CultureInfo.InvariantCulture);
    static double Amdahl(double n, double s) => 1 / (s + (1 - s) / n);
    static double Usl(double n, double s, double k) => n / (1 + s * (n - 1) + k * n * (n - 1));

    public static void Main()
    {
        // 1. Capacity C(n) for a few node counts, against Amdahl (kappa = 0) and the ideal line.
        foreach (int n in new[] { 1, 2, 4, 8, 16, 32, 64, 128 })
        {
            Console.WriteLine($"n {n}: ideal {F3(n)}, amdahl {F3(Amdahl(n, Sigma))}, usl {F3(Usl(n, Sigma, Kappa))}, requests per second {F3(Base * Usl(n, Sigma, Kappa))}");
        }

        // 2. Amdahl ceiling and the peak of the full law.
        double peak = Math.Sqrt((1 - Sigma) / Kappa);
        int lo = (int)Math.Floor(peak), hi = lo + 1;
        int best = Usl(lo, Sigma, Kappa) >= Usl(hi, Sigma, Kappa) ? lo : hi;
        Console.WriteLine($"amdahl ceiling {F3(1 / Sigma)}, peak n* {F3(peak)}, best whole node count {best} with C {F3(Usl(best, Sigma, Kappa))}");

        // 3. Fit sigma and kappa from measured throughput at n = 1, 4 and 16 (rounded to whole requests per second).
        var measured = new Dictionary<int, double>();
        foreach (int n in new[] { 1, 4, 16 }) measured[n] = Math.Floor(Base * Usl(n, Sigma, Kappa) + 0.5);
        Console.WriteLine("measured: " + string.Join(", ", measured.Select(kv => $"n {kv.Key} = {kv.Value.ToString("F0", CultureInfo.InvariantCulture)}")));
        // With y = n / C - 1 we have y / (n - 1) = sigma + kappa n, a straight line in n.
        double Point(int n) => (n / (measured[n] / measured[1]) - 1) / (n - 1);
        double kappaFit = (Point(16) - Point(4)) / (16 - 4);
        double sigmaFit = Point(4) - kappaFit * 4;
        Console.WriteLine($"fitted sigma {F3(sigmaFit)}, kappa {F3(kappaFit)}, peak n* {F3(Math.Sqrt((1 - sigmaFit) / kappaFit))}");

        // 4. Design response: split one coordination group of 64 nodes into 4 independent shards of 16.
        double one = Base * Usl(64, Sigma, Kappa);
        double four = 4 * Base * Usl(16, Sigma, Kappa);
        Console.WriteLine($"one group of 64: {F3(one)} requests per second; 4 shards of 16: {F3(four)} requests per second");
    }
}
