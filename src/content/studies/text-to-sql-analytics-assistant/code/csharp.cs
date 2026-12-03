// Schema retrieval, a validation gate for generated SQL, and a result sanity check, in C#.
// The catalog, the cost estimates and the totals are a toy example, not measurements.
using System;
using System.Collections.Generic;
using System.Linq;

public static class Program
{
    private const string Question = "revenue by region last month";
    private const int TokensPerTable = 240; // 20 columns at about 12 tokens each, with descriptions
    private static readonly string[] Names = { "orders", "customers", "products", "web_events", "employees", "refunds" };
    private static readonly string[] Keywords =
    {
        "revenue order amount month customer",
        "customer region segment signup",
        "product category price",
        "session page visit month",
        "employee salary department",
        "refund order amount month",
    };
    private static readonly string[] Needed = { "orders", "customers" }; // the tables a correct query has to use

    private static List<string> Rank(string question)
    {
        var words = new HashSet<string>(question.Split(' '));
        return Enumerable.Range(0, Names.Length)
            .Select(i => (Name: Names[i], Score: Keywords[i].Split(' ').Count(w => words.Contains(w))))
            .OrderByDescending(s => s.Score).ThenBy(s => s.Name, StringComparer.Ordinal)
            .Select(s => s.Name).ToList();
    }

    private static readonly HashSet<string> Allowed = new() { "orders", "customers", "products", "web_events", "refunds" };
    private const int LimitGb = 50;
    private static readonly Dictionary<string, int> EstimateGb = new() { ["q1"] = 4, ["q4"] = 900 }; // what EXPLAIN would report for the queries that reach that step

    private static string? Validate(string qid, string sql)
    {
        if (sql.Contains(';')) return "more than one statement";
        var tokens = sql.Split(' ');
        var first = tokens[0].ToLowerInvariant();
        if (first != "select" && first != "with") return "not read-only";
        for (var i = 0; i < tokens.Length - 1; i++)
        {
            var t = tokens[i].ToLowerInvariant();
            if ((t == "from" || t == "join") && !Allowed.Contains(tokens[i + 1].ToLowerInvariant())) return $"table {tokens[i + 1]} is not allowed";
        }
        var gb = EstimateGb[qid];
        if (gb > LimitGb) return $"estimated {gb} GB is over the {LimitGb} GB limit";
        return null;
    }

    public static void Main()
    {
        var ranked = Rank(Question);
        var full = Names.Length * TokensPerTable;
        Console.WriteLine($"full schema: {Names.Length} tables, {full} tokens");
        foreach (var k in new[] { 1, 2, 3 })
        {
            var picks = ranked.Take(k).ToList();
            var tokens = k * TokensPerTable;
            var missing = Needed.Where(t => !picks.Contains(t)).ToList();
            Console.WriteLine($"top-{k}: {string.Join(", ", picks)}; {tokens} tokens ({tokens * 100 / full}% of the schema); missing: {(missing.Count > 0 ? string.Join(", ", missing) : "none")}");
        }

        // Validation: one statement, read-only, allow-listed tables, then the EXPLAIN estimate against a limit.
        var queries = new (string Id, string Sql)[]
        {
            ("q1", "SELECT region, SUM(amount) FROM orders JOIN customers ON orders.customer_id = customers.id GROUP BY region"),
            ("q2", "DELETE FROM orders WHERE amount < 0"),
            ("q3", "SELECT * FROM salaries"),
            ("q4", "SELECT * FROM orders JOIN web_events ON 1 = 1"),
            ("q5", "SELECT region FROM orders; DROP TABLE orders"),
        };
        var accepted = 0;
        foreach (var (qid, sql) in queries)
        {
            var reason = Validate(qid, sql);
            if (reason == null)
            {
                accepted++;
                Console.WriteLine($"{qid}: accepted, estimated {EstimateGb[qid]} GB");
            }
            else
            {
                Console.WriteLine($"{qid}: rejected, {reason}");
            }
        }
        Console.WriteLine($"accepted {accepted} of {queries.Length} queries");

        // Result sanity check: the regions must add up to the approved metric's total, within 1 percent.
        const long metricTotal = 1200000;
        var runs = new (string Label, long[] Rows)[] { ("run 1", new long[] { 700000, 300000, 200000 }), ("run 2", new long[] { 700000, 300000, 350000 }) };
        foreach (var (label, rows) in runs)
        {
            var total = rows.Sum();
            var diff = Math.Abs(total - metricTotal);
            var tenths = diff * 1000 / metricTotal;
            var verdict = diff * 100 <= metricTotal ? "ok" : "flagged";
            Console.WriteLine($"{label}: regions sum to {total} against the metric total {metricTotal}, {tenths / 10}.{tenths % 10}% apart: {verdict}");
        }
    }
}
