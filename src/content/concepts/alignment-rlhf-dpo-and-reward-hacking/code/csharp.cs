// Preference tuning in numbers: a Bradley-Terry preference, the DPO loss, and best-of-n against a flawed reward.
using System;
using System.Globalization;
using System.Linq;

public static class Program
{
    private static string F(double x, int digits = 3) => x.ToString("F" + digits, CultureInfo.InvariantCulture);

    private static double Sigmoid(double x) => 1 / (1 + Math.Exp(-x));

    // -log sigmoid(beta * ((policy - reference) on the chosen answer minus the same on the rejected one)).
    private static (double Margin, double Loss) DpoLoss(double policyChosen, double policyRejected, double refChosen, double refRejected, double beta)
    {
        var margin = beta * ((policyChosen - refChosen) - (policyRejected - refRejected));
        return (margin, -Math.Log(Sigmoid(margin)));
    }

    public static void Main()
    {
        double rewardA = 1.2, rewardB = 0.4;
        Console.WriteLine($"chance A is preferred to B: {F(Sigmoid(rewardA - rewardB))}");
        Console.WriteLine($"chance B is preferred to A: {F(Sigmoid(rewardB - rewardA))}");

        // Log-probabilities of the chosen and the rejected answer under the tuned model and under the frozen reference.
        var start = DpoLoss(-11.0, -11.5, -11.0, -11.5, 0.1);
        var tuned = DpoLoss(-10.0, -12.0, -11.0, -11.5, 0.1);
        Console.WriteLine($"DPO at the start: margin {F(start.Margin, 2)}, loss {F(start.Loss)}");
        Console.WriteLine($"DPO after tuning: margin {F(tuned.Margin, 2)}, loss {F(tuned.Loss)}");

        // Best-of-n against a proxy reward that also pays for padding. Each candidate is (true quality, padding).
        (double Quality, double Padding)[] candidates = { (0.6, 0.0), (0.7, 0.0), (0.5, 0.4), (0.8, 0.0), (0.4, 0.8), (0.9, 0.0), (0.3, 1.0), (0.95, 0.0) };
        foreach (var n in new[] { 1, 2, 4, 8 })
        {
            var best = candidates.Take(n).OrderByDescending(c => c.Quality + c.Padding).First(); // the highest proxy reward
            Console.WriteLine($"best of {n}: proxy reward {F(best.Quality + best.Padding, 2)}, true quality {F(best.Quality, 2)}");
        }
    }
}
