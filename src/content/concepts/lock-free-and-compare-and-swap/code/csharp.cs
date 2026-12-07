// Lock-free and compare-and-swap: a tiny deterministic scheduler runs EVERY interleaving of the threads' steps.
// There are no real threads and no clock: a step is one indivisible action, and between two steps any other runnable thread may go first.
// Look for: a CAS retry loop is correct in every schedule but pays in failed swaps as threads are added, one thread can lose
// several times in a row while the others finish, and a plain CAS cannot tell A, B, A from "nothing changed" (the ABA problem).
// Real C# uses Interlocked.CompareExchange(ref location, newValue, comparand), which returns the value it found.
using System;
using System.Collections.Generic;
using System.Linq;

public static class Program
{
    // ---- Part 1: a shared counter. R read into a private copy, C compare-and-swap copy -> copy+1 (retry on failure),
    // ---- L lock, W write copy+1, U unlock.
    class CState
    {
        public int Shared, Owner;
        public int[] Pc, Tmp, Fails;
        public CState Copy() => new CState { Shared = Shared, Owner = Owner, Pc = (int[])Pc.Clone(), Tmp = (int[])Tmp.Clone(), Fails = (int[])Fails.Clone() };
    }

    class CResult { public int Total, Wrong, WorstFails, WorstOne; }

    static string[] CounterProgram(string variant, int iters)
    {
        var one = variant == "lock" ? new[] { "L", "R", "W", "U" } : new[] { "R", "C" };
        var ops = new List<string>();
        for (int i = 0; i < iters; i++) ops.AddRange(one);
        return ops.ToArray();
    }

    static bool CounterRunnable(CState st, string[] prog, int i)
    {
        if (st.Pc[i] >= prog.Length) return false;
        return !(prog[st.Pc[i]] == "L" && st.Owner != -1);
    }

    // Executes one step of thread i and returns the new state (the old one is left alone).
    static CState CounterStep(CState st, string[] prog, int i)
    {
        var s = st.Copy();
        var op = prog[s.Pc[i]];
        s.Pc[i]++;
        switch (op)
        {
            case "R": s.Tmp[i] = s.Shared; break;
            case "W": s.Shared = s.Tmp[i] + 1; break;
            case "L": s.Owner = i; break;
            case "U": s.Owner = -1; break;
            case "C":
                if (s.Shared == s.Tmp[i]) s.Shared = s.Tmp[i] + 1;
                else { s.Pc[i] -= 2; s.Fails[i]++; }
                break;
        }
        return s;
    }

    // Depth-first walk over every schedule. Counts schedules, wrong totals, and the worst retry cost seen.
    static CResult ExploreCounter(string variant, int threads, int iters)
    {
        var prog = CounterProgram(variant, iters);
        int expected = threads * iters;
        var start = new CState { Shared = 0, Owner = -1, Pc = new int[threads], Tmp = new int[threads], Fails = new int[threads] };
        var r = new CResult();
        void Walk(CState st)
        {
            var ready = new List<int>();
            for (int i = 0; i < threads; i++) if (CounterRunnable(st, prog, i)) ready.Add(i);
            if (ready.Count == 0)
            {
                r.Total++;
                if (st.Shared != expected) r.Wrong++;
                int sum = st.Fails.Sum();
                if (sum > r.WorstFails) r.WorstFails = sum;
                int one = st.Fails.Max();
                if (one > r.WorstOne) r.WorstOne = one;
                return;
            }
            foreach (var i in ready) Walk(CounterStep(st, prog, i));
        }
        Walk(start);
        return r;
    }

    // ---- Part 2: the ABA problem on a stack of nodes 1, 2, 3 (node 1 on top, 0 means none).
    // Thread 0 pops once: R reads top and its next node, C swaps top to that next node only if top is still the same
    // (and, for the tagged variant, only if the version counter is also unchanged).
    // Thread 1 pops twice (P, P) and then pushes back the first node it popped (H).
    // Three nodes, one pop by thread 0, two pops and one push by thread 1: exactly 1 node should remain.
    static readonly string[][] AbaProgs = { new[] { "R", "C" }, new[] { "P", "P", "H" } };

    class SState
    {
        public int Top, Ver, Fails;
        public int[] Next, Pc, Tmp;
        public List<int> Popped;
        public SState Copy() => new SState { Top = Top, Ver = Ver, Fails = Fails, Next = (int[])Next.Clone(), Pc = (int[])Pc.Clone(), Tmp = (int[])Tmp.Clone(), Popped = new List<int>(Popped) };
    }

    class SResult { public int Total, Wrong, FailedSwaps; public string Example = "-"; }

    static SState StackStep(SState st, bool tagged, int t)
    {
        var s = st.Copy();
        var op = AbaProgs[t][s.Pc[t]];
        s.Pc[t]++;
        switch (op)
        {
            case "R": s.Tmp = new[] { s.Top, s.Next[s.Top], s.Ver }; break;
            case "C":
                if (s.Top == s.Tmp[0] && (!tagged || s.Ver == s.Tmp[2])) { s.Top = s.Tmp[1]; s.Ver++; }
                else { s.Pc[t] -= 2; s.Fails++; }
                break;
            case "P":
                if (s.Top != 0) { s.Popped.Add(s.Top); s.Top = s.Next[s.Top]; s.Ver++; }
                break;
            case "H":
                if (s.Popped.Count > 0) { int n = s.Popped[0]; s.Next[n] = s.Top; s.Top = n; s.Ver++; }
                break;
        }
        return s;
    }

    static int StackLength(SState st)
    {
        int n = 0, at = st.Top;
        while (at != 0 && n < 10) { n++; at = st.Next[at]; }
        return n;
    }

    static SResult ExploreStack(bool tagged)
    {
        var start = new SState { Top = 1, Ver = 0, Fails = 0, Next = new[] { 0, 2, 3, 0 }, Pc = new[] { 0, 0 }, Tmp = new[] { 0, 0, 0 }, Popped = new List<int>() };
        var r = new SResult();
        var trail = new List<int>();
        void Walk(SState st)
        {
            var ready = new List<int>();
            for (int t = 0; t < 2; t++) if (st.Pc[t] < AbaProgs[t].Length) ready.Add(t);
            if (ready.Count == 0)
            {
                r.Total++;
                r.FailedSwaps += st.Fails;
                if (StackLength(st) != 1) { r.Wrong++; if (r.Example == "-") r.Example = string.Concat(trail); }
                return;
            }
            foreach (var t in ready) { trail.Add(t); Walk(StackStep(st, tagged, t)); trail.RemoveAt(trail.Count - 1); }
        }
        Walk(start);
        return r;
    }

    public static void Main()
    {
        Console.WriteLine("== counter: every thread adds 1 per increment, so the total must equal threads x increments");
        foreach (var (threads, iters) in new[] { (2, 1), (3, 1), (2, 2) })
        {
            Console.WriteLine($"-- {threads} threads x {iters} increments");
            foreach (var variant in new[] { "lock", "cas" })
            {
                var r = ExploreCounter(variant, threads, iters);
                Console.WriteLine($"{variant,-5} interleavings={r.Total,-6} wrong={r.Wrong,-4} worst failed swaps={r.WorstFails,-3} worst for one thread={r.WorstOne}");
            }
        }
        Console.WriteLine("== ABA: stack 1,2,3 on top to bottom; exactly 1 node should remain");
        foreach (var tagged in new[] { false, true })
        {
            var r = ExploreStack(tagged);
            var name = tagged ? "tagged" : "plain";
            Console.WriteLine($"{name,-6} interleavings={r.Total,-4} wrong={r.Wrong,-3} failed swaps={r.FailedSwaps,-3} first bad schedule={r.Example}");
        }
    }
}
