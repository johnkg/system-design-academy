// A build graph in C#: topological order, a cycle report, critical-path scheduling with a priority queue,
// a content-hash cache with incremental rebuilds, a shared remote cache, and a nondeterministic step.
// All names and numbers are an example, not measurements.
using System;
using System.Collections.Generic;
using System.Linq;

public static class Program
{
    // Targets: name, seconds to build, direct dependencies, source text.
    private static readonly (string Name, int Secs, string[] Deps, string Src)[] Targets =
    {
        ("base", 2, new string[0], "v1"), ("util", 3, new[] { "base" }, "v1"), ("proto", 4, new[] { "base" }, "v1"), ("net", 5, new[] { "util", "proto" }, "v1"),
        ("db", 6, new[] { "util" }, "v1"), ("api", 4, new[] { "net", "db" }, "v1"), ("ui", 3, new[] { "util" }, "v1"), ("app", 2, new[] { "api", "ui" }, "v1"), ("tests", 5, new[] { "app" }, "v1"),
        ("docs", 5, new string[0], "v1"), ("lint", 9, new string[0], "v1"),
    };

    private static List<string> names = new();
    private static Dictionary<string, int> dur = new();
    private static Dictionary<string, string[]> deps = new();
    private static Dictionary<string, List<string>> dependents = new();
    private static List<string> order = new();
    private static Dictionary<string, int> rank = new();
    private static Dictionary<string, string> source = new();
    private static readonly Dictionary<string, string> NoStamp = new(); // no step embeds a timestamp

    // Lower priority first, ties broken by name (ordinal), so the order is the same on every run.
    private static PriorityQueue<string, (int, string)> NewHeap() =>
        new(Comparer<(int, string)>.Create((a, b) => a.Item1 != b.Item1 ? a.Item1.CompareTo(b.Item1) : string.CompareOrdinal(a.Item2, b.Item2)));

    // 1. Topological order (Kahn). Returns the order and the targets that could never be placed (empty when there is no cycle).
    private static (List<string> Order, List<string> Stuck) TopoOrder(Dictionary<string, string[]> depMap, List<string> all)
    {
        var indeg = all.ToDictionary(n => n, n => depMap[n].Length);
        var heap = NewHeap();
        foreach (var n in all) if (indeg[n] == 0) heap.Enqueue(n, (0, n));
        var result = new List<string>();
        while (heap.Count > 0)
        {
            var n = heap.Dequeue();
            result.Add(n);
            foreach (var m in all)
                if (depMap[m].Contains(n) && --indeg[m] == 0) heap.Enqueue(m, (0, m));
        }
        return (result, all.Where(n => !result.Contains(n)).ToList());
    }

    // 3. Scheduling on workers. The priority function says which ready target goes first.
    private static (int Span, List<string> Log) Schedule(Func<string, int> priority, int workers)
    {
        var indeg = names.ToDictionary(n => n, n => deps[n].Length);
        var ready = NewHeap();
        foreach (var n in names) if (indeg[n] == 0) ready.Enqueue(n, (priority(n), n));
        var running = new List<(int End, string Name)>();
        var log = new List<string>();
        var now = 0;
        while (true)
        {
            while (ready.Count > 0 && running.Count < workers)
            {
                var n = ready.Dequeue();
                running.Add((now + dur[n], n));
                log.Add($"{n}@{now}");
            }
            if (running.Count == 0) break;
            now = running.Min(r => r.End);
            var done = running.Where(r => r.End == now).Select(r => r.Name).OrderBy(x => x, StringComparer.Ordinal).ToList();
            running = running.Where(r => r.End != now).ToList();
            foreach (var n in done)
                foreach (var m in dependents[n])
                    if (--indeg[m] == 0) ready.Enqueue(m, (priority(m), m));
        }
        return (now, log);
    }

    // 4. Content-hash cache. A target's cache key is a hash of its name, its source and the output hashes of its dependencies.
    private static uint Fnv(string s) // FNV-1a, 32 bits
    {
        uint h = 2166136261;
        foreach (var ch in s) { h ^= ch; h = unchecked(h * 16777619); }
        return h;
    }

    private static (List<string> Built, Dictionary<string, uint> Out) Build(Dictionary<uint, uint> cache, Dictionary<string, string> src, Dictionary<string, string> stamp)
    {
        var output = new Dictionary<string, uint>();
        var built = new List<string>();
        foreach (var n in order)
        {
            var key = Fnv($"{n}|{src[n]}|{string.Join(",", deps[n].Select(d => output[d]))}");
            if (!cache.ContainsKey(key))
            {
                built.Add(n);
                cache[key] = Fnv($"{key}|{(stamp.TryGetValue(n, out var s) ? s : "")}");
            }
            output[n] = cache[key];
        }
        return (built, output);
    }

    // Changed targets plus everything that depends on them, directly or not.
    private static List<string> Reachable(string[] changed)
    {
        var seen = new HashSet<string>(changed);
        var stack = new Stack<string>(changed);
        while (stack.Count > 0)
            foreach (var m in dependents[stack.Pop()])
                if (seen.Add(m)) stack.Push(m);
        return order.Where(n => seen.Contains(n)).ToList();
    }

    // 6. proto embeds a build time. If its cache entry is gone, rebuilding it gives different bytes, so every key downstream changes too.
    private static List<string> RebuildAfterEviction(string before, string after)
    {
        var cache = new Dictionary<uint, uint>();
        Build(cache, source, new Dictionary<string, string> { ["proto"] = before });
        var baseOut = cache[Fnv("base|v1|")];
        cache.Remove(Fnv($"proto|v1|{baseOut}"));
        return Build(cache, source, new Dictionary<string, string> { ["proto"] = after }).Built;
    }

    public static void Main()
    {
        names = Targets.Select(t => t.Name).OrderBy(x => x, StringComparer.Ordinal).ToList();
        foreach (var t in Targets)
        {
            dur[t.Name] = t.Secs;
            deps[t.Name] = t.Deps.OrderBy(x => x, StringComparer.Ordinal).ToArray();
            source[t.Name] = t.Src;
        }
        foreach (var n in names) dependents[n] = names.Where(m => deps[m].Contains(n)).ToList();

        order = TopoOrder(deps, names).Order;
        Console.WriteLine("build order: " + string.Join(" ", order));

        // 2. Cycle detection with a useful error: Kahn leaves the targets on a cycle (and anything behind it) unplaced.
        // Every one of them still depends on another unplaced target, so following those edges must repeat a name.
        var cyc = new Dictionary<string, string[]>
        {
            ["app"] = new[] { "core" }, ["codec"] = new[] { "app" }, ["core"] = new[] { "codec", "log" }, ["log"] = new string[0],
        };
        var stuck = TopoOrder(cyc, cyc.Keys.OrderBy(x => x, StringComparer.Ordinal).ToList()).Stuck;
        var path = new List<string>();
        var cur = stuck[0];
        while (!path.Contains(cur)) { path.Add(cur); cur = cyc[cur].First(d => stuck.Contains(d)); }
        var loop = path.Skip(path.IndexOf(cur)).Append(cur);
        Console.WriteLine("cycle: " + string.Join(" -> ", loop));

        // 3. Priority is the longest chain of work from a target to the end of the build (its critical path).
        foreach (var n in Enumerable.Reverse(order))
            rank[n] = dur[n] + dependents[n].Select(m => rank[m]).Append(0).Max();
        var cp = Schedule(n => -rank[n], 2);
        var alpha = Schedule(n => 0, 2);
        Console.WriteLine($"critical path {rank.Values.Max()} s, total work {dur.Values.Sum()} s");
        Console.WriteLine($"2 workers, longest chain first: {cp.Span} s ({string.Join(" ", cp.Log)})");
        Console.WriteLine($"2 workers, alphabetical: {alpha.Span} s");

        var remote = new Dictionary<uint, uint>();
        var first = Build(remote, source, NoStamp);
        Console.WriteLine($"first build: built {first.Built.Count}, util key output {first.Out["util"]:x8}");
        var edited = new Dictionary<string, string>(source) { ["db"] = "v2" };
        var second = Build(remote, edited, NoStamp);
        Console.WriteLine($"edit db: built {string.Join(" ", second.Built)} (reachable from db: {string.Join(" ", Reachable(new[] { "db" }))})");
        var third = Build(remote, source, NoStamp);
        Console.WriteLine($"revert db: built {third.Built.Count}");

        // 5. A second machine with an empty local state, sharing the remote cache, builds nothing for inputs already built.
        var other = Build(remote, source, NoStamp);
        Console.WriteLine($"second machine, same inputs, shared cache: built {other.Built.Count}");

        Console.WriteLine("proto output differs, entry evicted: built " + string.Join(" ", RebuildAfterEviction("t1", "t2")));
        Console.WriteLine("proto output identical, entry evicted: built " + string.Join(" ", RebuildAfterEviction("t1", "t1")));
    }
}
