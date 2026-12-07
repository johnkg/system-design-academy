// Memory model and visibility: a tiny deterministic scheduler runs EVERY order of the threads' steps (no real threads, no clock).
// Each thread has a private cache. A plain write lands in the writer's cache first and reaches shared memory later,
// as a separate step that may happen in any order. A plain read fills the cache once and then reuses that copy.
// Look for: plain code shows stale and out-of-order values in many schedules; a volatile write/read or a lock
// removes them in every schedule. Lowercase letters in a schedule are writes reaching memory (f = flag, d = data).
// Variables: 0 is the flag (stop, ready or instance), 1 is the data. Empty cache slot = -1.
using System;
using System.Collections.Generic;
using System.Linq;

public static class Program
{
    // Each step is (kind, variable, value). L lock, U unlock, w plain write, v volatile write,
    // r plain read, q volatile read; a read kind ending in E stops the thread if it read 1, ending in Z if it read 0.
    static (string, int, int) Op(string kind, int x = 0, int val = 0) => (kind, x, val);

    static (string, int, int)[] Prog(string scenario, bool main, string variant)
    {
        var L = Op("L"); var U = Op("U");
        switch (scenario, main, variant)
        {
            case ("stop", true, "plain"): return new[] { Op("w", 0, 1) };
            case ("stop", true, "volatile"): return new[] { Op("v", 0, 1) };
            case ("stop", true, _): return new[] { L, Op("w", 0, 1), U };
            case ("stop", false, "plain"): return new[] { Op("rE"), Op("rE"), Op("rE") };
            case ("stop", false, "volatile"): return new[] { Op("qE"), Op("qE"), Op("qE") };
            case ("stop", false, _): return new[] { L, Op("rE"), U, L, Op("rE"), U, L, Op("rE"), U };
            case ("publish", true, "plain"): return new[] { Op("w", 1, 42), Op("w", 0, 1) };
            case ("publish", true, "volatile"): return new[] { Op("w", 1, 42), Op("v", 0, 1) };
            case ("publish", true, _): return new[] { L, Op("w", 1, 42), Op("w", 0, 1), U };
            case ("dcl", true, "plain"): return new[] { L, Op("w", 1, 42), Op("w", 0, 1), U };
            case ("dcl", true, "volatile"): return new[] { L, Op("w", 1, 42), Op("v", 0, 1), U };
            case ("dcl", true, _): return new[] { L, Op("w", 1, 42), Op("w", 0, 1), U };
            case (_, false, "plain"): return new[] { Op("rZ"), Op("r", 1) };
            case (_, false, "volatile"): return new[] { Op("qZ"), Op("r", 1) };
            default: return new[] { L, Op("rZ"), Op("r", 1), U };
        }
    }

    class State
    {
        public int[] Mem; public int Owner; public int[] Pc; public int[][] Cache; public bool[][] Pend; public int Stale, Out;
        public State Copy() => new State
        {
            Mem = (int[])Mem.Clone(), Owner = Owner, Pc = (int[])Pc.Clone(),
            Cache = Cache.Select(c => (int[])c.Clone()).ToArray(), Pend = Pend.Select(p => (bool[])p.Clone()).ToArray(), Stale = Stale, Out = Out,
        };
    }

    class Result { public int Total, Bad; public string Example = "-"; }

    static bool Runnable(State st, (string, int, int)[][] progs, int i)
    {
        if (st.Pc[i] >= progs[i].Length) return false;
        return !(progs[i][st.Pc[i]].Item1 == "L" && st.Owner != -1);
    }

    static void FlushAll(State s, int i)
    {
        for (int x = 0; x < 2; x++) if (s.Pend[i][x]) { s.Mem[x] = s.Cache[i][x]; s.Pend[i][x] = false; }
    }

    // Executes one step of thread i and returns the new state (the old one is left alone).
    static State Step(State st, (string, int, int)[][] progs, int i)
    {
        var s = st.Copy();
        var (kind, x, val) = progs[i][s.Pc[i]];
        s.Pc[i]++;
        if (kind == "L") { s.Owner = i; s.Cache[i] = new[] { -1, -1 }; }
        else if (kind == "U") { FlushAll(s, i); s.Owner = -1; }
        else if (kind == "w") { s.Cache[i][x] = val; s.Pend[i][x] = true; }
        else if (kind == "v") { s.Cache[i][x] = val; s.Pend[i][x] = true; FlushAll(s, i); }
        else
        {
            if (kind[0] == 'q' || s.Cache[i][x] == -1) s.Cache[i][x] = s.Mem[x];
            int v = s.Cache[i][x];
            if (v != s.Mem[x]) s.Stale++;
            if (x == 1) s.Out = v;
            if ((kind.EndsWith("E") && v == 1) || (kind.EndsWith("Z") && v == 0))
            {
                s.Pc[i] = progs[i].Length;
                if (s.Owner == i) s.Owner = -1;
            }
        }
        return s;
    }

    // Plain writes reach memory one at a time, in any order: thread i publishes variable x.
    static State Flush(State st, int i, int x)
    {
        var s = st.Copy();
        s.Mem[x] = s.Cache[i][x];
        s.Pend[i][x] = false;
        return s;
    }

    // stop: how many reads were stale. publish and dcl: 0 reader saw nothing yet, 1 saw the data, 2 saw the flag but not the data.
    static int Outcome(string scenario, State st)
    {
        if (scenario == "stop") return st.Stale;
        return st.Out == -1 ? 0 : st.Out == 42 ? 1 : 2;
    }

    // Depth-first walk over every schedule. Returns how many there were and how many ended with a bad result.
    static Result Explore(string scenario, string variant)
    {
        var progs = new[] { Prog(scenario, true, variant), Prog(scenario, false, variant) };
        var start = new State
        {
            Mem = new[] { 0, 0 }, Owner = -1, Pc = new[] { 0, 0 }, Cache = new[] { new[] { -1, -1 }, new[] { -1, -1 } },
            Pend = new[] { new[] { false, false }, new[] { false, false } }, Stale = 0, Out = -1,
        };
        var r = new Result();
        var trail = new List<char>();
        void Walk(State st)
        {
            var moves = new List<(int, int)>();
            for (int i = 0; i < 2; i++) if (Runnable(st, progs, i)) moves.Add((i, -1));
            for (int i = 0; i < 2; i++) for (int x = 0; x < 2; x++) if (st.Pend[i][x]) moves.Add((i, x));
            if (moves.Count == 0)
            {
                r.Total++;
                int o = Outcome(scenario, st);
                if (scenario == "stop" ? o > 0 : o == 2) { r.Bad++; if (r.Example == "-") r.Example = new string(trail.ToArray()); }
                return;
            }
            foreach (var (i, x) in moves)
            {
                trail.Add(x == -1 ? "AB"[i] : "fd"[x]);
                Walk(x == -1 ? Step(st, progs, i) : Flush(st, i, x));
                trail.RemoveAt(trail.Count - 1);
            }
        }
        Walk(start);
        return r;
    }

    public static void Main()
    {
        foreach (var scenario in new[] { "stop", "publish", "dcl" })
        {
            Console.WriteLine($"== {scenario}");
            foreach (var variant in new[] { "plain", "volatile", "lock" })
            {
                var r = Explore(scenario, variant);
                Console.WriteLine($"{variant,-9} schedules={r.Total,-6} bad={r.Bad,-6} first bad schedule={r.Example}");
            }
        }
    }
}
