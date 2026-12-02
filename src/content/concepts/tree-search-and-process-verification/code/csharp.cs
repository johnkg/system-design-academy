// Success of a single chain and of a step-by-step search, on fixed numbers so that the output is the same every run.
using System;
using System.Globalization;

public static class Program
{
    private static string F(double x, int digits) => x.ToString("F" + digits, CultureInfo.InvariantCulture);

    private const double PStep = 0.7;  // chance that one proposed candidate is correct
    private const int Steps = 4;
    private const int Evaluations = 3; // evaluation samples per candidate

    private static double Chain(double p, int steps) => Math.Pow(p, steps);

    // Each step proposes `breadth` candidates; the verifier picks a correct one, when there is one, with probability `reliability`.
    private static double Search(double p, int steps, int breadth, double reliability)
    {
        var someCorrect = 1 - Math.Pow(1 - p, breadth);
        var step = someCorrect * (breadth > 1 ? reliability : 1.0);
        return Math.Pow(step, steps);
    }

    private static int Calls(int steps, int breadth) => steps * breadth * (1 + Evaluations);

    public static void Main()
    {
        Console.WriteLine($"single chain of {Steps} steps: {F(Chain(PStep, Steps), 3)}, 1 call");
        foreach (var (breadth, reliability) in new[] { (1, 1.0), (3, 1.0), (5, 1.0), (5, 0.9), (5, 0.7) })
            Console.WriteLine($"breadth {breadth}, verifier {F(reliability, 1)}: success {F(Search(PStep, Steps, breadth, reliability), 3)}, {Calls(Steps, breadth)} calls");
    }
}
