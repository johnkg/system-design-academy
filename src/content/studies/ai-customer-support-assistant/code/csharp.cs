// A confidence gate with its cost, and a write action that runs once, in C#.
using System;
using System.Collections.Generic;
using System.Linq;

public static class Program
{
    // Bands of questions by the assistant's confidence: lowest confidence in hundredths, questions, percent answered correctly.
    private static readonly (int Low, int Questions, int Pct)[] Bands = { (90, 400, 97), (70, 300, 85), (50, 200, 60), (0, 100, 25) };
    private const int WrongCost = 15, HandoffCost = 4; // dollars for a wrong answer shown to a customer, and for a hand-off to a person

    private static (int Answered, int Wrong, int Handed, int Cost) RunGate(int threshold)
    {
        var kept = Bands.Where(b => b.Low >= threshold).ToArray();
        var answered = kept.Sum(b => b.Questions);
        var correct = kept.Sum(b => b.Questions * b.Pct / 100);
        var total = Bands.Sum(b => b.Questions);
        var wrong = answered - correct;
        var handed = total - answered;
        return (answered, wrong, handed, wrong * WrongCost + handed * HandoffCost);
    }

    private static readonly Dictionary<string, int> Done = new();

    private static string StartReturn(int order, string key)
    {
        if (Done.ContainsKey(key)) return $"return for order {order}: already started, nothing repeated";
        Done[key] = order;
        return $"return for order {order}: started";
    }

    public static void Main()
    {
        Console.WriteLine($"per {Bands.Sum(b => b.Questions)} conversations: a wrong answer costs ${WrongCost}, a hand-off costs ${HandoffCost}");
        string? bestLabel = null;
        var bestCost = 0;
        foreach (var (label, threshold) in new[] { ("no gate", 0), ("gate 0.5", 50), ("gate 0.7", 70), ("gate 0.9", 90) })
        {
            var (answered, wrong, handed, cost) = RunGate(threshold);
            Console.WriteLine($"{label}: answered {answered}, wrong {wrong}, handed to a human {handed}, cost ${cost}");
            if (bestLabel == null || cost < bestCost) { bestLabel = label; bestCost = cost; }
        }
        Console.WriteLine($"cheapest: {bestLabel} at ${bestCost}");

        Console.WriteLine(StartReturn(4821, "k-1"));
        Console.WriteLine(StartReturn(4821, "k-1"));
    }
}
