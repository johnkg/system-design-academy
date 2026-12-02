// Exact attention for one query, computed block by block with a running softmax, on fixed numbers.
using System;
using System.Globalization;
using System.Linq;

public static class Program
{
    private static string F(double x, int digits = 3) => x.ToString("F" + digits, CultureInfo.InvariantCulture);

    public static void Main()
    {
        double[] scores = { 1.0, 0.5, 2.0, -1.0, 3.0, 0.1 }; // scores of one query against 6 positions
        double[] values = { 1.0, 2.0, 3.0, 4.0, 5.0, 6.0 };  // one number of value per position, to keep the example small
        const int block = 2;

        // Standard attention: the softmax over the whole row at once.
        var biggest = scores.Max();
        var exps = scores.Select(s => Math.Exp(s - biggest)).ToArray();
        var standard = exps.Select((e, i) => e * values[i]).Sum() / exps.Sum();
        Console.WriteLine($"standard attention output: {F(standard)}");

        // Block by block: keep a running maximum, a running sum and a running weighted output.
        double runningMax = double.NegativeInfinity, runningSum = 0, runningOut = 0;
        for (int start = 0; start < scores.Length; start += block)
        {
            var s = scores.Skip(start).Take(block).ToArray();
            var v = values.Skip(start).Take(block).ToArray();
            var newMax = Math.Max(runningMax, s.Max());
            var scale = double.IsNegativeInfinity(runningMax) ? 0.0 : Math.Exp(runningMax - newMax); // shrink what we had
            runningSum = runningSum * scale + s.Sum(x => Math.Exp(x - newMax));
            runningOut = runningOut * scale + s.Select((x, i) => Math.Exp(x - newMax) * v[i]).Sum();
            runningMax = newMax;
            Console.WriteLine($"block {start / block + 1}: max {F(runningMax, 1)}, scale {F(scale)}, sum {F(runningSum)}, output so far {F(runningOut / runningSum)}");
        }

        var tiled = runningOut / runningSum;
        Console.WriteLine($"block by block output: {F(tiled)}");
        Console.WriteLine($"same as standard: {(Math.Abs(tiled - standard) < 1e-9 ? "True" : "False")}");
    }
}
