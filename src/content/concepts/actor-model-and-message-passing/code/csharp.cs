// A toy actor: a bounded mailbox, one message handled at a time, deterministic ticks.
// Two senders (A on odd arrivals, B on even arrivals) send to one actor.
using System;
using System.Collections.Generic;

const int Ticks = 60;

bool Arrives(int t, int rate) => (t + 1) * rate / 10 > t * rate / 10;

(int sent, int dropped, int processed, int maxDepth, int depth, int backlog, List<string> log) Simulate(int rate, int cost, int capacity, string mode)
{
    var mailbox = new List<string>(); // message ids waiting, oldest first
    var backlogQ = new List<string>(); // sender side queue (backpressure mode only)
    int busy = 0; // ticks left on the current message
    string current = null;
    int sent = 0, dropped = 0, processed = 0, maxDepth = 0;
    var log = new List<string>();
    for (int t = 0; t < Ticks; t++)
    {
        if (Arrives(t, rate))
        {
            sent++;
            string name = sent % 2 == 1 ? "A" : "B";
            string msg = name + ((sent + 1) / 2);
            if (mode == "drop")
            {
                if (mailbox.Count < capacity) mailbox.Add(msg);
                else dropped++;
            }
            else
            {
                backlogQ.Add(msg);
            }
        }
        if (mode == "backpressure")
        {
            while (backlogQ.Count > 0 && mailbox.Count < capacity)
            {
                mailbox.Add(backlogQ[0]);
                backlogQ.RemoveAt(0);
            }
        }
        maxDepth = Math.Max(maxDepth, mailbox.Count);
        if (busy == 0 && mailbox.Count > 0)
        {
            current = mailbox[0];
            mailbox.RemoveAt(0);
            busy = cost;
        }
        if (busy > 0)
        {
            busy--;
            if (busy == 0)
            {
                processed++;
                log.Add(current);
            }
        }
    }
    return (sent, dropped, processed, maxDepth, mailbox.Count, backlogQ.Count, log);
}

bool PerSenderOrderKept(List<string> log)
{
    var last = new Dictionary<char, int> { ['A'] = 0, ['B'] = 0 };
    foreach (var m in log)
    {
        int n = int.Parse(m.Substring(1));
        if (n <= last[m[0]]) return false;
        last[m[0]] = n;
    }
    return true;
}

foreach (var mode in new[] { "drop", "backpressure" })
{
    var r = Simulate(8, 2, 8, mode);
    Console.WriteLine($"mode={mode} sent={r.sent} processed={r.processed} dropped={r.dropped}");
    Console.WriteLine($"  max mailbox depth={r.maxDepth} final depth={r.depth} sender backlog={r.backlog}");
    Console.WriteLine("  first handled: " + string.Join(" ", r.log.GetRange(0, 6)));
    Console.WriteLine("  per-sender order kept: " + (PerSenderOrderKept(r.log) ? "yes" : "no"));
}

var s = Simulate(4, 2, 8, "drop");
Console.WriteLine($"slow sender: sent={s.sent} processed={s.processed} dropped={s.dropped} max depth={s.maxDepth}");
