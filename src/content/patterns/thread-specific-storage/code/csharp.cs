// Thread-Specific Storage in C#: ThreadLocal<T> gives every thread its own value behind one object.
// For async/await code use AsyncLocal<T> instead, which flows with the logical call chain, not the thread.
// The threads are real, but a turnstile (test scaffolding, not part of the pattern) forces a fixed interleaving,
// so the output is the same on every run. Reading the slot itself takes no lock.
using System;
using System.Threading;

public static class Program
{
    private static readonly ThreadLocal<string?> RequestId = new(); // the accessor: one object, one slot per thread
    private static int _wrong;

    private static void Log(string request, string step) // deep helper: no id parameter, reads this thread's slot
    {
        var seen = RequestId.Value;
        if (seen != request) _wrong++;
        Console.WriteLine($"request {request} {step}: log shows id {seen}{(seen == request ? "" : " (WRONG)")}");
    }

    public static void Main()
    {
        var turnstile = new Turnstile(new[] { "A", "B", "A", "B", "A", "B" });
        void Worker(string request)
        {
            RequestId.Value = request; // fill this thread's slot
            try
            {
                turnstile.Turn(request, () => Log(request, "start"));
                turnstile.Turn(request, () => Log(request, "validate"));
                turnstile.Turn(request, () => Log(request, "save"));
            }
            finally { RequestId.Value = null; } // clear it: a pooled thread would carry the old id into its next job
        }

        var threads = new[] { new Thread(() => Worker("A")), new Thread(() => Worker("B")) };
        foreach (var t in threads) t.Start();
        foreach (var t in threads) t.Join();
        Console.WriteLine($"wrong log lines: {_wrong}");
        Console.WriteLine($"main thread sees id: {RequestId.Value ?? "none"}");
    }
}

public class Turnstile // lets each worker run its next step only when the schedule names it
{
    private readonly string[] _order;
    private int _pos;

    public Turnstile(string[] order) => _order = order;

    public void Turn(string name, Action action)
    {
        lock (this)
        {
            while (_order[_pos] != name) Monitor.Wait(this);
            action();
            _pos++;
            Monitor.PulseAll(this);
        }
    }
}
