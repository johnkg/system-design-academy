// Pipes and Filters in C#. Each filter takes a list of lines and returns a list (batch style).
// Lazy LINQ with IEnumerable (or yield return) would stream one item at a time, but a filter like dedupe needs state and a sort needs all input.
using System;
using System.Collections.Generic;
using System.Linq;

record Filter(string Name, Func<List<string>, List<string>> Apply);

class Pipeline
{
    private readonly List<Filter> _filters = new();

    public Pipeline Add(Filter filter)
    {
        _filters.Add(filter);
        return this; // Allows chaining: new Pipeline().Add(a).Add(b)
    }

    public List<string> Run(string label, List<string> items)
    {
        var current = items;
        foreach (var f in _filters)
        {
            current = f.Apply(current); // The output of one filter is the input of the next
            Console.WriteLine($"[{label}] {f.Name} -> {current.Count} lines");
        }
        return current;
    }
}

class Program
{
    static string Show(List<string> items) => "[" + string.Join(",", items.Select(s => "\"" + s + "\"")) + "]";

    static void Main()
    {
        var trim = new Filter("trim", items => items.Select(s => s.Trim()).ToList());
        var dropBlank = new Filter("dropBlank", items => items.Where(s => s != "").ToList());
        var lowercase = new Filter("lowercase", items => items.Select(s => s.ToLowerInvariant()).ToList());
        var dedupe = new Filter("dedupe", items => items.Distinct().ToList()); // Keeps a set of seen lines: needs state, but could still stream

        var lines = new List<string> { "  ERROR Disk full ", "", "# rotated at midnight", "info started", "ERROR disk full", "   ", "Info Started" };

        var analysis = new Pipeline().Add(trim).Add(dropBlank).Add(lowercase).Add(dedupe);
        var audit = new Pipeline().Add(trim).Add(dropBlank).Add(lowercase); // Same filters, no dedupe

        Console.WriteLine($"analysis: {Show(analysis.Run("analysis", lines))}");
        Console.WriteLine($"audit: {Show(audit.Run("audit", lines))}");
    }
}
