// A request that crosses k services in a row, and how often "independent" releases are really lockstep.
// Fixed toy numbers, no randomness.
using System;
using System.Globalization;

public static class Program
{
    const int HopMs = 20;

    static string F3(double x) => x.ToString("F3", CultureInfo.InvariantCulture);

    public static void Main()
    {
        // 1. Availability is p^k and latency adds up, if the services fail independently and every call is needed.
        foreach (double p in new[] { 0.999, 0.99 })
        {
            foreach (int k in new[] { 1, 2, 5, 10, 20 })
            {
                Console.WriteLine($"p {F3(p)}, k {k}: availability {F3(Math.Pow(p, k))}, latency {k * HopMs} ms");
            }
        }

        // 2. Change history of 100 changes over 6 services. A change always touches its own service;
        // when (i * 37) % 100 < coupling it also needs a change in the next service, so both must ship together.
        foreach (int coupling in new[] { 0, 10, 30, 60, 100 })
        {
            int lockstep = 0;
            int deploys = 0;
            for (int i = 0; i < 100; i++)
            {
                bool together = (i * 37) % 100 < coupling;
                if (together) lockstep++;
                deploys += together ? 2 : 1;
            }
            Console.WriteLine($"coupling {coupling}: {lockstep} of 100 changes lockstep, {deploys} deploys, {F3(deploys / 100.0)} services per change");
        }

        // 3. Merging: a chain of 5 services merged into 3, same per-service availability 0.999 and 20 ms per hop.
        foreach (int k in new[] { 5, 3 })
        {
            Console.WriteLine($"chain of {k}: availability {F3(Math.Pow(0.999, k))}, latency {k * HopMs} ms");
        }
    }
}
