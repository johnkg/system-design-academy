// Soft targets with a temperature, the distillation loss and a filtering funnel, on fixed numbers so that the output is the same every run.
using System;
using System.Globalization;
using System.Linq;

public static class Program
{
    private static string F(double x, int digits) => x.ToString("F" + digits, CultureInfo.InvariantCulture);

    private static double[] Softmax(double[] logits, double temperature = 1.0)
    {
        var exps = logits.Select(z => Math.Exp(z / temperature)).ToArray();
        var total = exps.Sum();
        return exps.Select(e => e / total).ToArray();
    }

    public static void Main()
    {
        double[] teacher = { 5.0, 2.0, -1.0 };
        double[] student = { 3.0, 2.0, 0.0 };
        const double T = 4.0;

        foreach (var temp in new[] { 1.0, T })
            Console.WriteLine($"teacher at T={F(temp, 0)}: " + string.Join(", ", Softmax(teacher, temp).Select(p => F(p, 3))));

        var softT = Softmax(teacher, T);
        var softS = Softmax(student, T);
        var kl = softT.Select((t, i) => t * Math.Log(t / softS[i])).Sum();
        var hard = -Math.Log(Softmax(student, 1.0)[0]); // the true label is class 0
        const double alpha = 0.5;
        var total = alpha * T * T * kl + (1 - alpha) * hard;
        Console.WriteLine($"soft loss (KL at T={F(T, 0)}) {F(kl, 3)}, scaled by T squared = {F(T * T, 0)}: {F(T * T * kl, 3)}");
        Console.WriteLine($"hard loss {F(hard, 3)}, combined with alpha {F(alpha, 1)}: {F(total, 3)}");

        // Filtering generated examples (illustrative rates).
        const int generated = 1000;
        var afterDuplicates = generated - generated * 15 / 100;
        var afterInvalid = afterDuplicates - afterDuplicates * 10 / 100;
        Console.WriteLine($"generated {generated}, after duplicates {afterDuplicates}, after invalid {afterInvalid}");

        // Weights in 16 bits take 2 bytes per parameter.
        foreach (var (name, billions) in new[] { ("teacher", 70), ("student", 7) })
            Console.WriteLine($"{name}: {billions}B parameters, {2 * billions} GB of weights");
    }
}
