// Without the pattern: each worker goes straight on to phase 2 when its own phase 1 is done.
// Real threads would make the order vary, so a single-threaded simulation replays a fixed order:
// workers finish phase 1 in order of their duration (worker 2 first, then 3, then 1).
using System;
using System.Collections.Generic;
using System.Linq;

record Worker(int Id, int Duration, int Partial);

class Program
{
    static void Main()
    {
        var workers = new List<Worker> { new(1, 3, 10), new(2, 1, 20), new(3, 2, 30) };
        var phase1Output = new Dictionary<int, int>(); // Shared: worker id -> partial result

        foreach (var w in workers.OrderBy(x => x.Duration))
        {
            phase1Output[w.Id] = w.Partial;
            Console.WriteLine($"worker {w.Id} finishes phase 1 (partial {w.Partial})");
            // No wait: phase 2 reads whatever is there right now
            Console.WriteLine($"worker {w.Id} starts phase 2, reads total {phase1Output.Values.Sum()}");
        }
        Console.WriteLine("expected total 60, so workers 2 and 3 used incomplete data");
    }
}
