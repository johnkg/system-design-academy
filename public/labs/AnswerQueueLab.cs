// .NET 10 SDK: dotnet run --file AnswerQueueLab.cs
// Fictional generation stage only. No model, network, threads or wall clock.
using System;
using System.Collections.Generic;
using System.Linq;

int[] arrivals = [2, 8, 2, 2]; // batches at 0, 500, 1000 and 1500 ms
const int workers = 2, serviceMs = 500, deadlineMs = 1000;
int offered = arrivals.Sum();

Result Simulate(int waitingSlots)
{
    var queue = new Queue<int>(); // arrival times of admitted requests
    int shed = 0, late = 0, timely = 0, maxMs = 0;
    for (int tick = 0; tick < arrivals.Length || queue.Count > 0; tick++)
    {
        int now = tick * serviceMs;
        // Previous service has finished. Admit this batch behind any older work.
        int batch = tick < arrivals.Length ? arrivals[tick] : 0;
        for (int i = 0; i < batch; i++)
        {
            if (queue.Count < workers + waitingSlots) queue.Enqueue(now);
            else shed++; // serve prepared sources immediately, no model call
        }
        // FIFO. Keep processing late work to expose the cost of stale requests.
        for (int i = 0; i < workers && queue.Count > 0; i++)
        {
            int elapsed = now + serviceMs - queue.Dequeue();
            maxMs = Math.Max(maxMs, elapsed);
            if (elapsed <= deadlineMs) timely++;
            else late++;
        }
        Check(queue.Count <= waitingSlots, "Waiting room overflow");
    }
    Check(timely + late + shed == offered, "Lost or double-counted request");
    Console.WriteLine($"{waitingSlots} waiting slots: {timely}/{offered} on time, {late} late, {shed} fallback, max generation latency {maxMs} ms");
    return new Result(timely, late, shed, maxMs);
}

var direct = Simulate(0);
var bounded = Simulate(2);
var deep = Simulate(6);
Check(direct == new Result(8, 0, 6, 500), "Direct admission baseline");
Check(bounded == new Result(10, 0, 4, 1000), "Small buffer baseline");
Check(deep == new Result(6, 8, 0, 2000), "Deep buffer baseline");
Console.WriteLine("PASS: queue limits, request accounting and three baseline traces");

static void Check(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}

record Result(int Timely, int Late, int Shed, int MaxMs);
