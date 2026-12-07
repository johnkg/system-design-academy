// API contract toy model: fixed toy data, no randomness.
using System;
using System.Collections.Generic;
using System.Linq;

public static class Program
{
    public static void Main()
    {
        var consumers = new List<(string Name, string[] Used)>
        {
            ("web", new[] { "id", "name", "status", "total", "currency" }),
            ("mobile", new[] { "id", "name", "status", "total" }),
            ("billing", new[] { "id", "total", "currency", "created" }),
            ("reports", new[] { "id", "status", "total", "created", "notes" }),
            ("partner", new[] { "id", "email", "status", "total" }),
        };
        int k = consumers.Count;

        // 1. Classify proposed changes and count the consumers each would break.
        // kind: add is non-breaking; remove, rename, tighten and meaning are breaking.
        // A schema diff flags remove, rename and tighten; a changed meaning keeps the same shape, so it is not flagged.
        var changes = new List<(string Id, string Text, string Kind, string Field)>
        {
            ("A", "add optional field discount", "add", "discount"),
            ("B", "remove field notes", "remove", "notes"),
            ("C", "rename total to amount", "rename", "total"),
            ("D", "tighten request field currency to 3 letters", "tighten", "currency"),
            ("E", "total changes from cents to dollars", "meaning", "total"),
            ("F", "add endpoint /orders/export", "add", "export"),
        };
        int breakingCount = 0, brokenTotal = 0;
        foreach (var (id, text, kind, field) in changes)
        {
            bool breaking = kind != "add";
            int broken = breaking ? consumers.Count(c => c.Used.Contains(field)) : 0;
            bool flagged = kind == "remove" || kind == "rename" || kind == "tighten";
            if (breaking) breakingCount++;
            brokenTotal += broken;
            Console.WriteLine($"change {id} {text}: {(breaking ? "breaking" : "additive")}, breaks {broken} of {k}, schema diff flags: {(flagged ? "yes" : "no")}");
        }
        Console.WriteLine($"breaking changes: {breakingCount} of {changes.Count}, consumer breaks in total: {brokenTotal}");

        // 2. Finish time in days. Without a contract the clients wait for the backend.
        // With a contract and a mock the three teams work at once; each late contract change costs 1 day at the end.
        int backend = 8, frontend = 6, mobile = 5;
        int sequential = backend + Math.Max(frontend, mobile);
        Console.WriteLine($"sequential: {sequential} days");
        foreach (int design in new[] { 1, 2, 4 })
        {
            foreach (int late in new[] { 0, 2, 4 })
            {
                int parallel = design + Math.Max(backend, Math.Max(frontend, mobile)) + late;
                Console.WriteLine($"contract {design} days, late changes {late}: parallel {parallel} days, saves {sequential - parallel}");
            }
        }

        // 3. Drift check: compare what the implementation returned with the contract.
        var contract = new List<(string Name, string Type)> { ("id", "int"), ("total", "int"), ("status", "string"), ("created", "string") };
        var observed = new List<(string Name, string Type)> { ("id", "int"), ("total", "string"), ("status", "string"), ("extra", "string") };
        var seen = observed.ToDictionary(o => o.Name, o => o.Type);
        var known = new HashSet<string>(contract.Select(c => c.Name));
        int drift = 0;
        foreach (var (name, type) in contract)
        {
            if (!seen.ContainsKey(name)) { Console.WriteLine($"drift: {name} missing"); drift++; }
            else if (seen[name] != type) { Console.WriteLine($"drift: {name} expected {type} got {seen[name]}"); drift++; }
        }
        foreach (var (name, _) in observed)
        {
            if (!known.Contains(name)) { Console.WriteLine($"drift: {name} undeclared"); drift++; }
        }
        Console.WriteLine($"drift findings: {drift}");
    }
}
