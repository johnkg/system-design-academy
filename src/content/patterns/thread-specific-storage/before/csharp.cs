// Without the pattern: the request id lives in one shared static field, so concurrent requests overwrite it.
// A fixed schedule replays two requests taking turns in one thread (a simulation, not real threads), so the output is the same on every run.
using System;

public static class Program
{
    private static string? _currentRequestId; // shared by every request
    private static int _wrong;

    private static void Log(string request, string step) // deep helper: reads the id from the static field
    {
        var seen = _currentRequestId;
        if (seen != request) _wrong++;
        Console.WriteLine($"request {request} {step}: log shows id {seen}{(seen == request ? "" : " (WRONG)")}");
    }

    public static void Main()
    {
        (string Request, string Step)[] schedule =
        {
            ("A", "start"), ("B", "start"), ("A", "validate"), ("B", "validate"), ("A", "save"), ("B", "save"),
        };
        foreach (var (request, step) in schedule)
        {
            if (step == "start") _currentRequestId = request;
            Log(request, step);
        }
        Console.WriteLine($"wrong log lines: {_wrong}");
    }
}
