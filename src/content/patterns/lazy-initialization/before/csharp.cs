// Without the pattern: every expensive service is built at startup, used or not.
using System;

class Program
{
    static void Main()
    {
        var services = new[] { ("search index", 50), ("report engine", 80), ("pdf renderer", 120) };

        var paid = 0;
        foreach (var (name, cost) in services)
        {
            Console.WriteLine($"startup: build {name} (cost {cost})");
            paid += cost;
        }
        Console.WriteLine($"startup cost paid: {paid}");
        Console.WriteLine("request: uses search index");
        Console.WriteLine($"cost of things never used: {paid - services[0].Item2}");
    }
}
