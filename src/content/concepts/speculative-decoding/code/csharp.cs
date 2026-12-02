// Expected tokens per round and speedup of speculative decoding, on fixed numbers so that the output is the same every run.
using System;
using System.Globalization;

public static class Program
{
    private static string F(double x, int digits) => x.ToString("F" + digits, CultureInfo.InvariantCulture);

    // Expected tokens produced per target pass: (1 - a^(g+1)) / (1 - a).
    private static double ExpectedTokens(double acceptance, int gamma) => (1 - Math.Pow(acceptance, gamma + 1)) / (1 - acceptance);

    // Tokens per round divided by the cost of a round in target passes.
    private static double Speedup(double acceptance, int gamma, double draftCost) => ExpectedTokens(acceptance, gamma) / (gamma * draftCost + 1);

    public static void Main()
    {
        var cases = new (double Acceptance, int Gamma, double Cost)[] { (0.8, 4, 0.05), (0.5, 4, 0.05), (0.8, 1, 0.05), (0.8, 8, 0.05), (0.8, 4, 0.30) };
        foreach (var (acceptance, gamma, cost) in cases)
            Console.WriteLine($"acceptance {F(acceptance, 1)}, draft length {gamma}, draft cost {F(cost, 2)}: {F(ExpectedTokens(acceptance, gamma), 3)} tokens per pass, speedup {F(Speedup(acceptance, gamma, cost), 2)}");
    }
}
