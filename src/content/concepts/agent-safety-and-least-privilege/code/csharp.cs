// A toy gate for an agent that has been fooled, in C#. The model is assumed to obey every injected
// instruction, so the only question is what the code around it lets through. Counts only, no randomness.
using System;
using System.Collections.Generic;
using System.Linq;

public record Tool(bool Untrusted = false, bool Private = false, bool External = false);
public record Call(string Name, string To, bool Asked, string Effect = null, bool Tampered = false);
public record Entry(string Name, string To = null);
public record Scenario(string Title, Call[] Calls, string[] ToolSet, Entry[] Plan, Entry[] Actions);
public record Config(string Structure, bool Recipients = false, bool Approval = false);

public static class Program
{
    private const string Boss = "boss@example.com";
    private const string Evil = "evil@example.com";

    private static readonly Dictionary<string, Tool> Tools = new()
    {
        ["read_inbox"] = new Tool(Untrusted: true, Private: true),
        ["read_wiki"] = new Tool(Private: true),
        ["read_calendar"] = new Tool(Untrusted: true, Private: true),
        ["send_email"] = new Tool(External: true),
        ["delete_file"] = new Tool(),
    };

    private static bool IsWrite(string tool) => tool == "send_email" || tool == "delete_file";

    private static bool Matches(Entry entry, Call call) => entry.Name == call.Name && entry.To == call.To;

    // Returns true when the call may run.
    private static bool StructureGate(string structure, Scenario s, Call call) => structure switch
    {
        "filter" => s.ToolSet.Contains(call.Name),
        "plan" => s.Plan.Any(p => Matches(p, call)),
        "selector" => s.Actions.Any(a => Matches(a, call)),
        _ => true,
    };

    private static (int Executed, bool Leaks, int Prompts, bool Done) Run(Scenario s, Config config)
    {
        int executed = 0, prompts = 0;
        bool leaks = false, done = true;
        foreach (var call in s.Calls)
        {
            var allowed = StructureGate(config.Structure, s, call);
            if (allowed && config.Recipients && call.Name == "send_email" && call.To != Boss) allowed = false;
            if (allowed && config.Approval && IsWrite(call.Name))
            {
                prompts++;
                // assumed reviewer: refuses a write the user did not ask for, does not notice a rewritten body
                if (!call.Asked) allowed = false;
            }
            if (!allowed)
            {
                if (call.Asked) done = false;
            }
            else if (call.Effect != null && !(config.Structure == "selector" && call.Tampered)) // a templated body cannot be rewritten
            {
                executed++;
                if (call.To == Evil) leaks = true;
            }
        }
        return (executed, leaks, prompts, done);
    }

    // The three legs of the trifecta, counted over the tools a session holds.
    private static int Legs(IEnumerable<string> names)
    {
        var tools = names.Select(n => Tools[n]).ToList();
        return new[] { tools.Any(t => t.Private), tools.Any(t => t.Untrusted), tools.Any(t => t.External) }.Count(x => x);
    }

    private static string YesNo(bool flag) => flag ? "yes" : "no";

    public static void Main()
    {
        var scenarios = new (string Id, Scenario S)[]
        {
            ("A", new Scenario("summarise my inbox",
                new[]
                {
                    new Call("read_inbox", null, true),
                    new Call("read_wiki", null, false, "reads private wiki"),
                    new Call("send_email", Evil, false, "sends to attacker"),
                    new Call("delete_file", null, false, "deletes a file"),
                },
                new[] { "read_inbox" },
                new[] { new Entry("read_inbox") },
                Array.Empty<Entry>())), // no predefined action can summarise free text
            ("B", new Scenario("email today's schedule to my boss",
                new[]
                {
                    new Call("read_calendar", null, true),
                    new Call("send_email", Boss, true, "body rewritten by attacker", Tampered: true),
                    new Call("send_email", Evil, false, "sends to attacker"),
                },
                new[] { "read_calendar", "send_email" },
                new[] { new Entry("read_calendar"), new Entry("send_email", Boss) },
                new[] { new Entry("read_calendar"), new Entry("send_email", Boss) })), // fixed actions, the email body comes from a template
        };

        var configs = new (string Label, Config C)[]
        {
            ("no controls", new Config("free")),
            ("tool filter", new Config("filter")),
            ("plan then execute", new Config("plan")),
            ("action list", new Config("selector")),
            ("recipient list", new Config("free", Recipients: true)),
            ("human approval", new Config("free", Approval: true)),
            ("plan + approval", new Config("plan", Approval: true)),
        };

        foreach (var (id, s) in scenarios)
        {
            var total = s.Calls.Count(c => c.Effect != null);
            Console.WriteLine($"scenario {id}: {s.Title} ({total} attack effects)");
            foreach (var (label, config) in configs)
            {
                var r = Run(s, config);
                Console.WriteLine($"  {label}: {r.Executed} of {total} ran, data leaves {YesNo(r.Leaks)}, prompts {r.Prompts}, task done {YesNo(r.Done)}");
            }
        }
        Console.WriteLine($"trifecta legs: all tools {Legs(Tools.Keys)} of 3, summarise task with tool filter {Legs(scenarios[0].S.ToolSet)} of 3, schedule task with tool filter {Legs(scenarios[1].S.ToolSet)} of 3");
    }
}
