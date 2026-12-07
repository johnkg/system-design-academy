// Without the pattern: the consumer polls the queue in a loop. A tiny deterministic scheduler replaces real
// threads (explicit ticks, consumer first, then producer) so the output is the same on every run.
using System;
using System.Collections.Generic;

public static class Program
{
    private const int ProducerAt = 4; // the producer adds its job on this tick

    public static void Main()
    {
        var queue = new Queue<string>();
        int polls = 0, wasted = 0;

        for (int tick = 1; ; tick++)
        {
            // consumer's turn: check the queue, and check again next tick if it was empty
            polls++;
            if (queue.Count == 0)
            {
                wasted++;
                Console.WriteLine($"tick {tick}: consumer polls queue: empty (wasted poll {wasted})");
            }
            else
            {
                Console.WriteLine($"tick {tick}: consumer polls queue: takes {queue.Dequeue()}");
                break;
            }
            // producer's turn
            if (tick == ProducerAt)
            {
                queue.Enqueue("job-1");
                Console.WriteLine($"tick {tick}: producer adds job-1");
            }
        }
        Console.WriteLine($"polls: {polls}, wasted polls: {wasted}");
    }
}
