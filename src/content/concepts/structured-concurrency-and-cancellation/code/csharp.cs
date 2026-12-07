// Structured concurrency and cancellation: a deterministic simulation on a VIRTUAL clock (plain numbers, no real timers).
// A parent starts three child tasks. Each task is a list of steps; the end of a step is an await point where it may check the cancel token.
// Look for: fire-and-forget leaves orphan work and unseen errors; a scope that never checks the token waits for everything;
// a scope with checks stops at the next await point, runs cleanup, and leaves no orphan.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

public static class Program
{
    const int Cleanup = 10; // virtual ms of cleanup a cancelled task runs (closing a connection, releasing a lock)
    const int None = 1000000; // "never" on the virtual clock

    static readonly int[][] Steps = { new[] { 20, 20, 20 }, new[] { 25, 25 }, new[] { 40, 40, 40, 40 } };
    const int FailingTask = 1; // the second task, "orders", is the one that can fail

    class Row { public int WorkEnd, End; public string Status = "done"; }
    class Outcome { public int Exit, LastEnd, Orphan, Wasted, Cancelled, Unseen; }

    // mode: "loose" (fire and forget), "scope" (scope waits, tasks never check the token), "checked" (scope plus token checks)
    static Outcome Simulate(string mode, bool fail, int deadline)
    {
        int failAt = fail ? Steps[FailingTask].Sum() : None;
        int signal = Math.Min(failAt, deadline); // when the parent decides to stop: first failure or the deadline
        var rows = new List<Row>();
        for (int t = 0; t < Steps.Length; t++)
        {
            var steps = Steps[t];
            var ends = new List<int>();
            int acc = 0;
            foreach (var s in steps) { acc += s; ends.Add(acc); }
            var row = new Row { WorkEnd = steps.Sum(), Status = t == FailingTask && fail ? "failed" : "done" };
            if (mode == "checked")
            {
                // the token is checked before each step after the first, so the last boundary never checks
                for (int k = 0; k < ends.Count - 1; k++)
                {
                    if (ends[k] >= signal) { row.WorkEnd = ends[k]; row.Status = "cancelled"; break; }
                }
            }
            row.End = row.Status == "cancelled" ? row.WorkEnd + Cleanup : row.WorkEnd;
            rows.Add(row);
        }
        int lastEnd = rows.Max(r => r.End);
        int exit = mode == "loose" && signal != None ? signal : lastEnd;
        var o = new Outcome { Exit = exit, LastEnd = lastEnd };
        foreach (var r in rows)
        {
            if (mode == "loose")
            {
                o.Orphan += Math.Max(0, r.WorkEnd - exit);
                if (r.Status == "failed" && r.End > exit) o.Unseen++;
            }
            if (signal != None) o.Wasted += Math.Max(0, r.WorkEnd - signal);
        }
        o.Cancelled = rows.Count(r => r.Status == "cancelled");
        return o;
    }

    // The real shape in C#: there is no scope type, so the convention is one CancellationTokenSource per group of children.
    // A child that fails cancels the source, siblings observe the token at their awaits (here: a registration on the token),
    // and the parent awaits every child before it returns.
    static async Task SelfCheck()
    {
        using var cts = new CancellationTokenSource();
        var gate = new TaskCompletionSource();
        using var reg = cts.Token.Register(() => gate.TrySetCanceled(cts.Token));
        async Task Slow() { await gate.Task; }
        async Task Broken()
        {
            await Task.Yield();
            cts.Cancel();
            throw new InvalidOperationException("boom");
        }
        var slow = Slow();
        var broken = Broken();
        try { await Task.WhenAll(slow, broken); } catch (InvalidOperationException) { }
        if (!slow.IsCanceled || !broken.IsFaulted) throw new Exception("scope did not cancel the sibling");
    }

    public static void Main()
    {
        var cases = new (string, bool, int)[]
        {
            ("orders fails at 50, no deadline", true, None),
            ("nothing fails, deadline 100", false, 100),
            ("orders fails at 50, deadline 40", true, 40),
            ("nothing fails, no deadline", false, None),
        };
        foreach (var (label, fail, deadline) in cases)
        {
            Console.WriteLine($"== {label}");
            foreach (var mode in new[] { "loose", "scope", "checked" })
            {
                var r = Simulate(mode, fail, deadline);
                Console.WriteLine($"{mode,-8} parent exits={r.Exit,-4} last work ends={r.LastEnd,-4} orphan work={r.Orphan,-4} work after stop={r.Wasted,-4} cancelled={r.Cancelled} unseen errors={r.Unseen}");
            }
        }
        SelfCheck().GetAwaiter().GetResult();
    }
}
