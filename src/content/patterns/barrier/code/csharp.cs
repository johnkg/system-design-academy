// Barrier in C#. This is a single-threaded simulation, not real threads: nothing actually blocks.
// A tiny scheduler replays a fixed arrival order (by duration) and Arrive() returns the released parties
// once the last one arrives. With real threads use System.Threading.Barrier, whose SignalAndWait() blocks the caller.
using System;
using System.Collections.Generic;
using System.Linq;

class Barrier
{
    private readonly int _parties;
    private readonly Action _action; // Runs once, when the last party arrives
    private List<string> _waiting = new();

    public Barrier(int parties, Action action) { _parties = parties; _action = action; }

    // Returns the released parties when this one is last, otherwise an empty list (the caller waits)
    public List<string> Arrive(string name)
    {
        _waiting.Add(name);
        if (_waiting.Count < _parties)
        {
            Console.WriteLine($"{name} arrives, waits ({_waiting.Count} of {_parties})");
            return new List<string>();
        }
        Console.WriteLine($"{name} is the last party, barrier opens");
        _action();
        var released = _waiting;
        _waiting = new List<string>(); // Reset, so the same barrier works for the next phase (cyclic)
        return released;
    }
}

record Worker(int Id, int Duration, int Partial);

class Program
{
    static void Main()
    {
        var workers = new List<Worker> { new(1, 3, 10), new(2, 1, 20), new(3, 2, 30) };
        var phase1Output = new Dictionary<int, int>();

        var barrier = new Barrier(workers.Count,
            () => Console.WriteLine($"barrier action: phase 1 total is {phase1Output.Values.Sum()}"));

        foreach (var w in workers.OrderBy(x => x.Duration))
        {
            phase1Output[w.Id] = w.Partial;
            Console.WriteLine($"worker {w.Id} finishes phase 1 (partial {w.Partial})");
            foreach (var name in barrier.Arrive($"worker {w.Id}"))
                Console.WriteLine($"{name} starts phase 2, reads total {phase1Output.Values.Sum()}");
        }
    }
}
