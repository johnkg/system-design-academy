// A latency budget for three pipeline designs, and a reply that stops when the user interrupts, in C#.
// All times are milliseconds. The numbers are an example budget, not measurements.
using System;

public static class Program
{
    private const int SilenceWait = 500, Network = 100; // wait before the end of speech is declared, and the round trip to the device
    private const int Budget = 1200;

    // recognise the whole recording, write the whole reply, synthesise all of it
    private static int WaitForEachStage() => SilenceWait + 800 + 1800 + 1200 + Network;

    // final transcript, first model token, first audio chunk
    private static int Streamed() => SilenceWait + 150 + 300 + 200 + Network;

    private static int EarlyStart(int hitPercent)
    {
        var hit = SilenceWait + 300 + 200 + Network; // the partial transcript was already right
        var miss = Streamed() + 300;                 // restart after the final transcript changed, 300 ms of work wasted
        return (hitPercent * hit + (100 - hitPercent) * miss) / 100;
    }

    private static void Report(string name, int ms)
    {
        var verdict = $"{Math.Abs(ms - Budget)} ms {(ms > Budget ? "over" : "under")} the {Budget} ms budget";
        Console.WriteLine($"{name}: first audio after {ms} ms, {verdict}");
    }

    public static void Main()
    {
        Report("wait for each stage", WaitForEachStage());
        Report("stream between stages", Streamed());
        Report("stream and start early (80% right)", EarlyStart(80));

        // Barge-in: the user speaks while the reply is playing, so the rest of the reply is cancelled.
        const int chunks = 5, interruptAfter = 2;
        var played = Math.Min(interruptAfter, chunks);
        Console.WriteLine($"reply of {chunks} chunks, user interrupts after chunk {interruptAfter}: {played} played, {chunks - played} cancelled");
    }
}
