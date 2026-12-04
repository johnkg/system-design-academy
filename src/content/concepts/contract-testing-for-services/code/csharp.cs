// A tiny contract checker: each consumer lists the fields and types it reads, the provider response is a list of
// (field, type) pairs, extra fields are ignored. Runs six provider changes and compares with a strict schema diff.
using System;
using System.Collections.Generic;
using System.Linq;

public static class Program
{
    private static readonly List<(string Field, string Type)> Base = new()
    {
        ("id", "int"), ("name", "string"), ("email", "string"), ("plan", "string"), ("balance", "int"), ("nickname", "string"),
    };

    private static readonly List<(string Name, List<(string Field, string Type)> Expected)> Consumers = new()
    {
        ("web", new() { ("id", "int"), ("name", "string"), ("email", "string") }),
        ("mobile", new() { ("id", "int"), ("name", "string") }),
        ("billing", new() { ("id", "int"), ("plan", "string"), ("balance", "int") }),
    };

    private static List<(string Field, string Type)> Remove(List<(string Field, string Type)> resp, string field) =>
        resp.Where(p => p.Field != field).ToList();

    private static List<(string Field, string Type)> Rename(List<(string Field, string Type)> resp, string field, string newName) =>
        resp.Select(p => (p.Field == field ? newName : p.Field, p.Type)).ToList();

    private static List<(string Field, string Type)> Add(List<(string Field, string Type)> resp, string field, string typeName) =>
        resp.Concat(new[] { (field, typeName) }).ToList();

    private static List<(string Field, string Type)> Retype(List<(string Field, string Type)> resp, string field, string typeName) =>
        resp.Select(p => (p.Field, p.Field == field ? typeName : p.Type)).ToList();

    private static List<string> Check(List<(string Field, string Type)> expected, List<(string Field, string Type)> resp)
    {
        var actual = resp.ToDictionary(p => p.Field, p => p.Type);
        var problems = new List<string>();
        foreach (var (field, typeName) in expected)
        {
            if (!actual.ContainsKey(field)) problems.Add($"{field} missing");
            else if (actual[field] != typeName) problems.Add($"{field} is {actual[field]}, expected {typeName}");
        }
        return problems;
    }

    private static int StrictDiff(List<(string Field, string Type)> resp)
    {
        var oldMap = Base.ToDictionary(p => p.Field, p => p.Type);
        var newMap = resp.ToDictionary(p => p.Field, p => p.Type);
        var removed = oldMap.Count(kv => !newMap.ContainsKey(kv.Key));
        var added = newMap.Count(kv => !oldMap.ContainsKey(kv.Key));
        var changed = oldMap.Count(kv => newMap.ContainsKey(kv.Key) && newMap[kv.Key] != kv.Value);
        return removed + added + changed;
    }

    public static void Main()
    {
        var scenarios = new List<(string Label, List<(string Field, string Type)> Resp)>
        {
            ("baseline", Base),
            ("remove email", Remove(Base, "email")),
            ("rename name to full_name", Rename(Base, "name", "full_name")),
            ("add locale", Add(Base, "locale", "string")),
            ("balance becomes string", Retype(Base, "balance", "string")),
            ("remove nickname", Remove(Base, "nickname")),
        };

        var totalFailures = 0;
        var totalFlags = 0;
        foreach (var (label, resp) in scenarios)
        {
            Console.WriteLine($"scenario: {label}");
            var broken = 0;
            foreach (var (name, expected) in Consumers)
            {
                var problems = Check(expected, resp);
                if (problems.Count > 0)
                {
                    broken++;
                    Console.WriteLine($"  {name}: FAIL ({string.Join("; ", problems)})");
                }
                else
                {
                    Console.WriteLine($"  {name}: pass");
                }
            }
            var verdict = broken == 0 ? "can deploy" : "cannot deploy";
            var flags = StrictDiff(resp);
            Console.WriteLine($"  can-i-deploy: {verdict} ({broken} of {Consumers.Count} consumers broken)");
            Console.WriteLine($"  strict schema diff: {flags} changes flagged");
            totalFailures += broken;
            totalFlags += flags;
        }

        Console.WriteLine($"total: {totalFailures} consumer failures, {totalFlags} strict schema flags");
    }
}
