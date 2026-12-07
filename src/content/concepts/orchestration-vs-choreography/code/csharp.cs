// Orchestration vs choreography on a toy 5-step process: order, payment, inventory, shipping, notify.
// Toy counting model, no randomness. Assumptions are in the comments.
using System;
using System.Collections.Generic;
using System.Linq;

public static class Program
{
    const int Steps = 5;

    // 1. Add a new step after step `after` (0 = first, 5 = last).
    // Orchestration: the coordinator is the only existing component that changes.
    // Choreography: the step that follows must listen to the new step's event, and, if the new step can fail,
    // every step before it must listen to the new failure event to undo its own work.
    static int OrchestrationChanges() => 1;
    static int ChoreographyChanges(int after, bool needsUndo) => (after < Steps ? 1 : 0) + (needsUndo ? after : 0);

    static List<string> FindCycle(Dictionary<string, string[]> graph)
    {
        var state = new Dictionary<string, int>();
        var path = new List<string>();

        List<string> Visit(string node)
        {
            state[node] = 1;
            path.Add(node);
            foreach (var next in graph.TryGetValue(node, out var list) ? list : new string[0])
            {
                state.TryGetValue(next, out int s);
                if (s == 1)
                {
                    var loop = path.Skip(path.IndexOf(next)).ToList();
                    loop.Add(next);
                    return loop;
                }
                if (s == 0)
                {
                    var found = Visit(next);
                    if (found != null) return found;
                }
            }
            path.RemoveAt(path.Count - 1);
            state[node] = 2;
            return null;
        }

        foreach (var node in graph.Keys.ToList())
        {
            state.TryGetValue(node, out int s);
            if (s == 0)
            {
                var found = Visit(node);
                if (found != null) return found;
            }
        }
        return null;
    }

    public static void Main()
    {
        foreach (int after in new[] { 0, 2, 5 })
            Console.WriteLine($"add step after {after}, undo needed: orchestration changes {OrchestrationChanges()}, choreography changes {ChoreographyChanges(after, true)}");
        Console.WriteLine($"add step after 2, no undo needed: orchestration changes {OrchestrationChanges()}, choreography changes {ChoreographyChanges(2, false)}");
        Console.WriteLine($"add step after 5, no undo needed: orchestration changes {OrchestrationChanges()}, choreography changes {ChoreographyChanges(5, false)}");

        // 2. Step `failAt` fails after the earlier steps completed.
        // Orchestration: 1 failure reply to the coordinator, then 1 undo command per completed step.
        // Choreography: 1 failure event, then each completed step undoes its work and publishes one event for the one before it.
        // Places to look for the process state: orchestration has one record, choreography has one per service that ran.
        foreach (int failAt in new[] { 2, 4, 5 })
        {
            int done = failAt - 1;
            int orch = 1 + done;
            int choreo = 1 + done;
            Console.WriteLine($"fail at step {failAt}: orchestration {orch} messages, 1 place to look; choreography {choreo} messages, {failAt} places to look");
        }

        // 3. A cyclic event chain: find a loop in who-listens-to-whom.
        var listensTo = new Dictionary<string, string[]>
        {
            ["order"] = new[] { "inventory" },
            ["inventory"] = new[] { "payment" },
            ["payment"] = new[] { "order" },
            ["shipping"] = new[] { "payment" },
        };
        var cycle = FindCycle(listensTo);
        Console.WriteLine(cycle != null ? $"cycle found: {string.Join(" -> ", cycle)}" : "no cycle");
        listensTo.Remove("payment");
        Console.WriteLine(FindCycle(listensTo) != null ? "cycle found" : "no cycle after removing one listener");
    }
}
