// Multi-agent toy models in C#. All numbers are made-up examples, not measurements.
using System;
using System.Globalization;

public static class Program
{
    private const int Base = 1000; // tokens of instructions and tools every call reads
    private const int Msg = 400; // tokens of output per message

    // A call reads the base plus everything said so far in its context.
    private static int SequentialTokens(int calls)
    {
        var total = 0;
        for (var i = 0; i < calls; i++) total += Base + Msg * i + Msg; // read the earlier messages, write one
        return total;
    }

    public static void Main()
    {
        // 1. A chain of handoffs where each step is right with probability p, independently.
        foreach (var n in new[] { 1, 3, 5, 10 })
        {
            var chance = 1.0;
            for (var i = 0; i < n; i++) chance *= 0.95;
            Console.WriteLine($"chain of {n} handoffs at 0.95 each: {chance.ToString("F3", CultureInfo.InvariantCulture)}");
        }

        // 2. Tokens for 4 independent subtasks.
        int subtasks = 4, rounds = 3;
        var single = SequentialTokens(subtasks); // one agent, one growing context, 4 calls in order
        var plan = Base + 300; // orchestrator reads the task and writes a 300 token plan
        var workers = subtasks * (Base + Msg); // each worker starts fresh: no shared history
        var synth = 300 + Msg * subtasks + Msg; // orchestrator reads the 4 results and writes the answer
        var orchestrated = plan + workers + synth;
        var debate = SequentialTokens(subtasks * rounds); // 4 agents, 3 rounds, one shared transcript
        Console.WriteLine($"one agent in order: {single} tokens, {subtasks} calls in a row");
        Console.WriteLine($"orchestrator and {subtasks} workers: {orchestrated} tokens, 3 calls in a row");
        Console.WriteLine($"debate of {subtasks} agents, {rounds} rounds: {debate} tokens, {subtasks * rounds} calls in a row");

        // 3. Shared scratchpad against one owner reading a mailbox. Budget 10, two agents each spend 6.
        var shared = 10;
        int readA = shared, readB = shared; // both read before either writes
        shared = readA - 6;
        shared = readB - 6; // the second write overwrites the first
        Console.WriteLine($"shared state: budget left {shared}, spent 12 of 10");
        int owned = 10, accepted = 0, rejected = 0;
        foreach (var ask in new[] { 6, 6 }) // the owner handles one message at a time
        {
            if (ask <= owned) { owned -= ask; accepted++; } else rejected++;
        }
        Console.WriteLine($"owner with mailbox: budget left {owned}, accepted {accepted}, rejected {rejected}");
    }
}
