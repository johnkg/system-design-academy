// Guarded Suspension in C#. Real code would use Monitor.Wait and Monitor.PulseAll (or BlockingCollection); here a
// tiny deterministic scheduler models the interleaving: explicit ticks, and a waiting caller that is parked and
// resumed by a notify. It shows the rules of the pattern, not real thread behaviour.
using System;
using System.Collections.Generic;

public static class Program
{
    private const int ProducerAt = 4; // the producer adds its job on this tick
    public static int Tick;
    public static void Log(string text) => Console.WriteLine($"tick {Tick}: {text}");

    public static void Main()
    {
        var queue = new GuardedQueue();
        const int wastedPolls = 0; // a suspended caller never loops, so there are no polls to waste

        for (Tick = 1; Tick <= ProducerAt; Tick++)
        {
            if (Tick == 1) queue.Take("consumer");
            else if (Tick < ProducerAt) Log("consumer is suspended (no checks)");
            else queue.Put("job-1");
        }
        Console.WriteLine($"guard checks: {queue.Checks}, wasted polls: {wastedPolls}");
    }
}

public class GuardedQueue // guarded object
{
    private readonly Queue<string> _items = new();
    private string? _waiter; // the suspended caller, if any
    public int Checks { get; private set; }

    private bool Guard() // guard condition: there is a job to take
    {
        Checks++;
        return _items.Count > 0;
    }

    public void Take(string caller, bool resumed = false)
    {
        string verb = resumed ? "resumes, checks" : "checks";
        if (!Guard()) // the caller re-checks the guard every time it wakes, never assumes it
        {
            Program.Log($"{caller} {verb} guard: false, suspends");
            _waiter = caller;
            return;
        }
        Program.Log($"{caller} {verb} guard: true, takes {_items.Dequeue()}");
    }

    public void Put(string job) // changes the state first, then notifies
    {
        _items.Enqueue(job);
        Program.Log($"producer adds {job}, notifies");
        string? caller = _waiter;
        _waiter = null;
        if (caller != null) Take(caller, true); // the woken caller runs the guard check again
    }
}
