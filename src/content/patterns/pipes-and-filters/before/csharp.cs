// Without the pattern: one function does every step, and the audit job gets its own copy.
using System;
using System.Collections.Generic;
using System.Linq;

class Program
{
    static List<string> CleanForAnalysis(List<string> input)
    {
        var seen = new HashSet<string>();
        var output = new List<string>();
        foreach (var raw in input)
        {
            var line = raw.Trim();
            if (line == "") continue;
            var lower = line.ToLowerInvariant();
            if (!seen.Add(lower)) continue;
            output.Add(lower);
        }
        return output;
    }

    // Copy of the function above, with the dedupe step cut out. The two copies will drift apart.
    static List<string> CleanForAudit(List<string> input)
    {
        var output = new List<string>();
        foreach (var raw in input)
        {
            var line = raw.Trim();
            if (line == "") continue;
            output.Add(line.ToLowerInvariant());
        }
        return output;
    }

    static string Show(List<string> items) => "[" + string.Join(",", items.Select(s => "\"" + s + "\"")) + "]";

    static void Main()
    {
        var lines = new List<string> { "  ERROR Disk full ", "", "# rotated at midnight", "info started", "ERROR disk full", "   ", "Info Started" };
        Console.WriteLine($"analysis: {Show(CleanForAnalysis(lines))}");
        Console.WriteLine($"audit: {Show(CleanForAudit(lines))}");
    }
}
