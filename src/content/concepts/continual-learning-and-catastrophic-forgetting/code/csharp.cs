// A two-task toy model with one shared weight, an EWC-style quadratic penalty, replay, and two small calculations, on fixed numbers.
// Task A wants the weight at 1, task B wants it at 3. Losses: A = (F / 2) * (w - 1)^2 with F = 2, B = (w - 3)^2.
using System;
using System.Globalization;
using System.Linq;

public static class Program
{
    private const double Fisher = 2.0;
    private const double ABest = 1.0, BBest = 3.0;

    private static string F(double x, int digits) => x.ToString("F" + digits, CultureInfo.InvariantCulture);

    private static double LossA(double w) => Fisher / 2 * Math.Pow(w - ABest, 2);

    private static double LossB(double w) => Math.Pow(w - BBest, 2);

    private static double WithPenalty(double lam)
    {
        // Minimize LossB(w) + (lam / 2) * Fisher * (w - ABest)^2. Setting the derivative to zero gives:
        var c = lam * Fisher / 2;
        return (BBest + c * ABest) / (1 + c);
    }

    public static void Main()
    {
        var w0 = ABest;
        Console.WriteLine($"after task A: w {F(w0, 2)}, task A loss {F(LossA(w0), 2)}, task B loss {F(LossB(w0), 2)}");
        foreach (var lam in new[] { 0, 1, 10 })
        {
            var w = WithPenalty(lam);
            Console.WriteLine($"penalty {lam}: w {F(w, 2)}, task A loss {F(LossA(w), 2)}, task B loss {F(LossB(w), 2)}");
        }

        // Replay: train on a mix, 25 percent task A and 75 percent task B. The mix is minimized at w = 3 - 2 * p.
        const double p = 0.25;
        var wr = BBest - (BBest - ABest) * p;
        Console.WriteLine($"replay {(int)(p * 100)} percent: w {F(wr, 2)}, task A loss {F(LossA(wr), 2)}, task B loss {F(LossB(wr), 2)}");

        // A Fisher-style importance: the mean of squared per-example gradients of the loss for one weight.
        double[] grads = { 0.5, -1.5, 2.0, -1.0 };
        var fisher = grads.Sum(g => g * g) / grads.Length;
        Console.WriteLine($"importance from squared gradients: {F(fisher, 3)}");

        // LoRA parameter count for one 4096 by 4096 matrix at rank 16.
        const int d = 4096, k = 4096, r = 16;
        const int full = d * k;
        const int lora = d * r + r * k;
        Console.WriteLine($"full {full}, LoRA {lora}, share {F(100.0 * lora / full, 2)} percent");
    }
}
