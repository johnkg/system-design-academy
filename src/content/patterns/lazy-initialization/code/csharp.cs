// Lazy Initialization in C#. The race demo is single-threaded: a tiny scheduler replays a fixed
// order of steps, so the interleaving is the same on every run. Real code would use Lazy<T>, which is thread safe by default.
using System;
using System.Collections.Generic;
using System.Linq;

class Lazy
{
    private readonly string _name;
    private readonly int _cost;
    private object? _value;
    public int Builds;
    public int Paid;

    public Lazy(string name, int cost) { _name = name; _cost = cost; }

    // Check and build are one step here, which is what a lock (or Lazy<T>) gives you
    public object Get()
    {
        if (_value != null)
        {
            Console.WriteLine($"{_name}: cached");
            return _value;
        }
        Console.WriteLine($"{_name}: build (cost {_cost})");
        Builds++;
        Paid += _cost;
        _value = new object();
        return _value;
    }

    // The unsafe halves, used only by the scheduler below
    public bool IsEmpty() => _value == null;
    public void BuildNow(string who)
    {
        Console.WriteLine($"{who} builds {_name} (cost {_cost})");
        Builds++;
        Paid += _cost;
        _value = new object(); // Overwrites an instance another thread may already hold
    }
}

class Program
{
    static void Main()
    {
        Console.WriteLine("-- lazy: first use builds, later uses reuse");
        var services = new[] { new Lazy("search index", 50), new Lazy("report engine", 80), new Lazy("pdf renderer", 120) };
        Console.WriteLine("startup: nothing built, cost paid 0");
        services[0].Get();
        services[0].Get();
        var paid = services.Sum(s => s.Paid);
        Console.WriteLine($"cost paid {paid}, cost avoided {80 + 120} (report engine and pdf renderer never used)");

        Console.WriteLine("-- race: naive check then build, fixed interleaving");
        var naive = new Lazy("report engine", 80);
        var sawEmpty = new Dictionary<string, bool>();
        var schedule = new[] { ("A", "check"), ("B", "check"), ("A", "build"), ("B", "build") };
        foreach (var (who, step) in schedule)
        {
            if (step == "check")
            {
                sawEmpty[who] = naive.IsEmpty();
                Console.WriteLine($"{who} checks: {(sawEmpty[who] ? "empty" : "cached")}");
            }
            else if (sawEmpty[who])
            {
                naive.BuildNow(who);
            }
        }
        Console.WriteLine($"builds {naive.Builds}, cost paid {naive.Paid}, and the first instance is overwritten");

        Console.WriteLine("-- fixed: check and build as one step, like holding a lock");
        var safe = new Lazy("report engine", 80);
        foreach (var who in new[] { "A", "B" })
        {
            Console.Write($"{who} gets ");
            safe.Get();
        }
        Console.WriteLine($"builds {safe.Builds}, cost paid {safe.Paid}");
    }
}
