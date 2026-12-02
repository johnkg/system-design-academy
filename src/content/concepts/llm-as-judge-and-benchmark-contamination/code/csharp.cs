// Win-rate interval, contamination inflation and pass^k, on fixed numbers so that the output is the same every run.
using System;
using System.Globalization;

public static class Program
{
    private static string F(double x, int digits) => x.ToString("F" + digits, CultureInfo.InvariantCulture);

    private static (double Low, double High) WinRateInterval(int wins, int n)
    {
        var p = (double)wins / n;
        var half = 1.96 * Math.Sqrt(p * (1 - p) / n);
        return (p - half, p + half);
    }

    private static double ReportedScore(double trueSkill, double leaked) => (1 - leaked) * trueSkill + leaked;

    public static void Main()
    {
        foreach (var (wins, n) in new[] { (60, 100), (240, 400) })
        {
            var (low, high) = WinRateInterval(wins, n);
            Console.WriteLine($"win rate {wins}/{n}: 95% interval {F(100 * low, 1)} to {F(100 * high, 1)} percent");
        }

        foreach (var leaked in new[] { 0.0, 0.2, 0.5 })
            Console.WriteLine($"true skill 0.60, leaked {F(leaked, 1)}: reported {F(ReportedScore(0.60, leaked), 2)}");

        foreach (var k in new[] { 1, 4, 8 })
            Console.WriteLine($"success 0.90 per run, pass^{k}: {F(Math.Pow(0.90, k), 3)}");
    }
}
