// Without the pattern: check-then-act on shared state with no lock. Threads are simulated by a tiny scheduler
// that runs one step of the chosen thread at a time, so the unlucky interleaving is the same on every run.
using System;
using System.Collections.Generic;

public static class Program
{
    private static int _tickets = 1; // Shared state, one ticket left

    private static IEnumerator<bool> Buyer(string name)
    {
        int seen = _tickets; // step 1: check
        Console.WriteLine($"{name} checks: {seen} left");
        yield return true;
        if (seen > 0) // step 2: act on a value that may be stale
        {
            _tickets -= 1;
            Console.WriteLine($"{name} sells: {_tickets} left");
        }
    }

    public static void Main()
    {
        var threads = new Dictionary<string, IEnumerator<bool>> { ["A"] = Buyer("A"), ["B"] = Buyer("B") };
        foreach (var id in new[] { "A", "B", "A", "B" }) threads[id].MoveNext(); // A checks, B checks, A sells, B sells

        Console.WriteLine($"sold 2 tickets, but only 1 existed ({_tickets} left)");
    }
}
