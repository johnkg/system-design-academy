// The diffusion noise schedule and sampling cost, on fixed numbers so that the output is the same every run.
using System;
using System.Collections.Generic;
using System.Globalization;

public static class Program
{
    private static string F(double x, int digits = 3) => x.ToString("F" + digits, CultureInfo.InvariantCulture);

    public static void Main()
    {
        const int T = 1000;
        double alphaBar = 1.0;
        var signal = new SortedDictionary<int, double>();
        for (int t = 1; t <= T; t++)
        {
            var beta = 0.0001 + (0.02 - 0.0001) * (t - 1) / (T - 1); // linear schedule, as in the DDPM paper
            alphaBar *= 1 - beta; // the share of the original image that is left after t steps
            if (t == 100 || t == 500 || t == 1000) signal[t] = alphaBar;
        }
        foreach (var (t, a) in signal)
            Console.WriteLine($"step {t}: image share {F(Math.Sqrt(a))}, noise share {F(Math.Sqrt(1 - a))}");

        double x0 = 0.8, noise = -0.5;
        const int step = 500;
        var xt = Math.Sqrt(signal[step]) * x0 + Math.Sqrt(1 - signal[step]) * noise;
        Console.WriteLine($"x0 {x0.ToString("0.0", CultureInfo.InvariantCulture)} with noise {noise.ToString("0.0", CultureInfo.InvariantCulture)} at step {step}: {F(xt)}");

        const double predicted = -0.4;
        Console.WriteLine($"training loss for predicted noise {predicted.ToString("0.0", CultureInfo.InvariantCulture)}: {F(Math.Pow(noise - predicted, 2))}");

        const int msPerCall = 50;
        foreach (var steps in new[] { 1000, 50 })
            Console.WriteLine($"{steps} steps: {steps} network calls, {F(steps * msPerCall / 1000.0, 1)} s per image");
    }
}
