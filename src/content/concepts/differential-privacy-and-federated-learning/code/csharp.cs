// Federated averaging and one differentially private SGD step, on fixed numbers so that the output is the same every run.
using System;
using System.Globalization;
using System.Linq;

public static class Program
{
    private static string F(double x, int digits) => x.ToString("F" + digits, CultureInfo.InvariantCulture);

    private static double Index(double q, double t, double sigma) => q * Math.Sqrt(t) / sigma / (0.01 * Math.Sqrt(10000) / 4.0);

    public static void Main()
    {
        // 1. FederatedAveraging: the server averages client models weighted by how many examples each client has.
        var clients = new (int N, double[] W)[] { (600, new[] { 1.0, 2.0 }), (300, new[] { 2.0, 0.0 }), (100, new[] { 4.0, 8.0 }) };
        double total = clients.Sum(c => c.N);
        var weighted = new[] { 0, 1 }.Select(i => clients.Sum(c => c.N * c.W[i]) / total).ToArray();
        var plain = new[] { 0, 1 }.Select(i => clients.Sum(c => c.W[i]) / clients.Length).ToArray();
        Console.WriteLine("weighted average " + string.Join(", ", weighted.Select(x => F(x, 3))));
        Console.WriteLine("plain average " + string.Join(", ", plain.Select(x => F(x, 3))));

        // Local updates per round: u = E * n_k / B (the paper's Table 2 uses E = 20, B = 10, 600 examples per client).
        const int E = 20, B = 10, NK = 600;
        Console.WriteLine($"local updates per round {E * NK / B}");
        const int fedsgdRounds = 626, fedavgRounds = 18; // rounds to 99% on MNIST (IID), from the paper's Table 2
        Console.WriteLine($"rounds {fedsgdRounds} against {fedavgRounds}, {F((double)fedsgdRounds / fedavgRounds, 1)}x fewer");

        // 2. Clipping: each per-example gradient is scaled to norm at most C.
        const double clip = 1.0;
        var grads = new[] { new[] { 3.0, 4.0 }, new[] { 0.3, 0.4 }, new[] { 6.0, 8.0 } };
        var clipped = new System.Collections.Generic.List<double[]>();
        foreach (var g in grads)
        {
            var norm = Math.Sqrt(g.Sum(x => x * x));
            var scale = 1 / Math.Max(1.0, norm / clip);
            clipped.Add(g.Select(x => x * scale).ToArray());
            Console.WriteLine($"gradient norm {F(norm, 1)} -> scale {F(scale, 2)} -> " + string.Join(", ", g.Select(x => F(x * scale, 2))));
        }
        var summed = new[] { 0, 1 }.Select(i => clipped.Sum(c => c[i])).ToArray();
        Console.WriteLine("sum of clipped gradients " + string.Join(", ", summed.Select(x => F(x, 2))));

        // 3. Noise scale: the Gaussian noise added to the sum has standard deviation sigma * C; the average divides by the lot size.
        const double sigma = 4.0, c4 = 4.0;
        const int lot = 600, steps = 10000;
        const double q = 0.01;
        var stdSum = sigma * c4;
        var stdAvg = stdSum / lot;
        Console.WriteLine($"noise std on the sum {F(stdSum, 1)}, after dividing by the lot size {lot}: {F(stdAvg, 3)}");

        // Toy signal to noise: assume 100000 parameters and example gradients of norm 4 that all point the same way.
        const double d = 100000, gradNorm = 4.0;
        var ratio = stdSum * Math.Sqrt(d) / (lot * Math.Min(gradNorm, c4));
        Console.WriteLine($"noise to signal per step {F(ratio, 2)}, after {steps} steps {F(ratio / Math.Sqrt(steps), 3)}");

        // 4. Privacy cost grows like q * sqrt(T) / sigma (Theorem 1 of the paper, constants unknown): an index, not an epsilon.
        Console.WriteLine($"cost index {F(Index(q, steps, sigma), 2)} at {steps} steps, {F(Index(q, 4 * steps, sigma), 2)} at {4 * steps} steps");
        Console.WriteLine($"paper epsilon 1.26 at 100 epochs, 2.55 at 400 epochs: ratio {F(2.55 / 1.26, 2)}");
        Console.WriteLine($"paper, strong composition 9.34 against moments accountant 1.26: {F(9.34 / 1.26, 1)}x");
    }
}
