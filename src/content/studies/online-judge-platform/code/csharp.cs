// A verdict from limits and test cases, contest standings that survive a rejudge, a burst queue at contest end,
// fair queue order and a toy similarity check, in C#.
// All numbers are an example, not measurements.
using System;
using System.Collections.Generic;
using System.Linq;

public static class Program
{
    private const int CpuLimitMs = 1000, MemLimitMb = 256, WallFactor = 3; // the wall clock limit catches sleepers that use no CPU

    // One test run is (cpu ms, wall ms, memory MB, exit code, program output, expected output).
    private static readonly (int cpu, int wall, int mem, int code, string got, string want)[] Base =
    {
        (120, 130, 40, 0, "42\n", "42"),
        (300, 320, 40, 0, "7", "7"),
        (450, 460, 64, 0, "100 \n", "100"),
        (900, 910, 128, 0, "x", "x"),
    };

    private static (string verdict, int ran) Judge((int cpu, int wall, int mem, int code, string got, string want)[] tests)
    {
        // Run the tests in order and stop at the first one that fails.
        for (var i = 0; i < tests.Length; i++)
        {
            var t = tests[i];
            if (t.mem > MemLimitMb) return ("Memory limit exceeded", i + 1);
            if (t.cpu > CpuLimitMs || t.wall > CpuLimitMs * WallFactor) return ("Time limit exceeded", i + 1);
            if (t.code != 0) return ("Runtime error", i + 1);
            if (t.got.Trim() != t.want.Trim()) return ("Wrong answer", i + 1);
        }
        return ("Accepted", tests.Length);
    }

    private static (int cpu, int wall, int mem, int code, string got, string want)[] Variant(int index, (int cpu, int wall, int mem, int code, string got, string want) run)
    {
        var tests = ((int cpu, int wall, int mem, int code, string got, string want)[])Base.Clone();
        tests[index] = run;
        return tests;
    }

    // Standings: rank by problems solved, then by penalty. Penalty is the minute of each accepted problem plus 20 minutes
    // for every wrong attempt before it. Compile errors and attempts after an accept do not count.
    // The last field says the verdict came from a faulty test, so a rejudge can fix it.
    private static readonly (int minute, string user, string prob, string verdict, bool bad)[] Log =
    {
        (5, "bo", "A", "CE", false),
        (10, "ana", "A", "AC", false),
        (25, "bo", "A", "WA", false),
        (30, "cy", "B", "WA", true),
        (31, "bo", "A", "AC", false),
        (40, "ana", "B", "WA", true),
        (55, "ana", "B", "AC", false),
    };

    private static List<string> Standings(IEnumerable<(int minute, string user, string prob, string verdict, bool bad)> log)
    {
        var solved = new Dictionary<string, int> { ["ana"] = 0, ["bo"] = 0, ["cy"] = 0 };
        var penalty = new Dictionary<string, int> { ["ana"] = 0, ["bo"] = 0, ["cy"] = 0 };
        var wrong = new Dictionary<string, int>();
        var done = new HashSet<string>();
        foreach (var e in log)
        {
            var key = e.user + "/" + e.prob;
            if (done.Contains(key)) continue;
            if (e.verdict == "AC")
            {
                done.Add(key);
                solved[e.user] += 1;
                penalty[e.user] += e.minute + 20 * (wrong.ContainsKey(key) ? wrong[key] : 0);
            }
            else if (e.verdict != "CE")
            {
                wrong[key] = (wrong.ContainsKey(key) ? wrong[key] : 0) + 1;
            }
        }
        var order = solved.Keys.OrderBy(u => -solved[u]).ThenBy(u => penalty[u]).ThenBy(u => u, StringComparer.Ordinal).ToList();
        return order.Select((u, i) => $"{i + 1}. {u}: {solved[u]} solved, penalty {penalty[u]}").ToList();
    }

    // Contest end burst. 90 percent of the users submit about once every 2 minutes, 10 percent retry up to 6 times a minute.
    // Rates are kept as twice the per minute rate, so that every number is a whole number.
    private static (int arrivals, int capacity, int queue, int wait) Burst(int users, int cap, int workers, int judgeSeconds, int seconds)
    {
        int normal = users * 9 / 10, heavy = users / 10;
        int arrivals = (normal * Math.Min(1, 2 * cap) + heavy * Math.Min(12, 2 * cap)) / 120;
        int capacity = workers / judgeSeconds;
        int queue = Math.Max(0, arrivals - capacity) * seconds;
        return (arrivals, capacity, queue, queue / capacity);
    }

    // Toy similarity: share of distinct words that two solutions have in common. Real checkers normalise names first.
    private static int Similarity(string a, string b)
    {
        var x = new HashSet<string>(a.Split(' '));
        var y = new HashSet<string>(b.Split(' '));
        var common = x.Count(w => y.Contains(w));
        var union = new HashSet<string>(x);
        union.UnionWith(y);
        return common * 100 / union.Count;
    }

    public static void Main()
    {
        var submissions = new List<(string name, (int cpu, int wall, int mem, int code, string got, string want)[] tests)>
        {
            ("correct", Base),
            ("off by one", Variant(2, (450, 460, 64, 0, "41", "42"))),
            ("slow loop", Variant(1, (1400, 1420, 40, 0, "7", "7"))),
            ("sleeper", Variant(0, (10, 3500, 40, 0, "42", "42"))),
            ("memory hog", Variant(3, (900, 910, 300, 0, "x", "x"))),
            ("crash", Variant(0, (5, 6, 10, 139, "", "42"))),
        };
        var ranTotal = 0;
        foreach (var (name, tests) in submissions)
        {
            var (verdict, ran) = Judge(tests);
            ranTotal += ran;
            var detail = verdict == "Accepted" ? $"{ran} of {tests.Length} tests" : $"on test {ran}";
            Console.WriteLine($"{name}: {verdict} ({detail})");
        }
        Console.WriteLine($"tests run: {ranTotal} of {submissions.Count * Base.Length}");

        Console.WriteLine("standings before the rejudge");
        foreach (var line in Standings(Log)) Console.WriteLine(line);
        var rejudged = Log.Select(e => (e.minute, e.user, e.prob, e.bad ? "AC" : e.verdict, e.bad));
        Console.WriteLine("standings after the rejudge");
        foreach (var line in Standings(rejudged)) Console.WriteLine(line);

        foreach (var (cap, workers) in new[] { (6, 300), (2, 300), (1, 300), (6, 640) })
        {
            var (arrivals, capacity, queue, wait) = Burst(6000, cap, workers, 6, 300);
            Console.WriteLine($"cap {cap}/min, {workers} workers: {arrivals}/s arrive, {capacity}/s judged, queue {queue}, last wait {wait} s");
        }
        var need = 105 * 6;
        Console.WriteLine($"Little: 105/s x 6 s = {need} workers, with 30 percent headroom {need * 130 / 100}");

        // Fair order: take one submission per user per round, so one flooder cannot push the others to the back. Assume they arrived as ana's 3, then bo's 2, then cy's 1.
        var queued = new Dictionary<string, int> { ["ana"] = 3, ["bo"] = 2, ["cy"] = 1 };
        var names = queued.Keys.OrderBy(u => u, StringComparer.Ordinal).ToList();
        var fair = new List<string>();
        var fifo = new List<string>();
        for (var r = 1; r <= 3; r++) foreach (var u in names) if (r <= queued[u]) fair.Add(u + r);
        foreach (var u in names) for (var r = 1; r <= queued[u]; r++) fifo.Add(u + r);
        Console.WriteLine("fair order: " + string.Join(" ", fair));
        Console.WriteLine($"cy1 is served at position {fair.IndexOf("cy1") + 1}, first come first served would be {fifo.IndexOf("cy1") + 1}");

        var s1 = "read n sum loop print total";
        var s2 = "read n loop sum print total";
        var s3 = "read n sort print first";
        Console.WriteLine($"similarity s1/s2 {Similarity(s1, s2)}%, s1/s3 {Similarity(s1, s3)}%");
    }
}
