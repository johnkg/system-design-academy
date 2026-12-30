// .NET 10 SDK: dotnet run --file NotificationLab.cs
// One in-memory scheduler, fixed one-second windows. No network or clock.
using System;
using System.Collections.Generic;
using System.Linq;

const int quota = 10, bulkFloor = 2, retryLimit = 1, maxAttempts = 3;
int[] arrivals = [9, 6, 2, 0];
var urgent = new Queue<int>();
var bulk = new Queue<int>(Enumerable.Range(1, 15));
var retries = new Queue<int>();
var attempts = new Dictionary<int, int>();
var failed = new List<int>();
var accepted = new List<int>();
var trace = new List<(int Fresh, int Bulk, int Retry)>();
int nextId = 0, bulkSent = 0;

void TryCode(int id)
{
    int count = attempts[id] = attempts.GetValueOrDefault(id) + 1;
    // Explicit rejections only. Code 1 always fails and code 2 fails once.
    bool rejected = id == 1 || (id == 2 && count == 1);
    if (!rejected) accepted.Add(id);
    else if (count < maxAttempts) retries.Enqueue(id);
    else failed.Add(id);
}

Console.WriteLine("second  fresh  bulk  retry  urgent-waiting  bulk-waiting");
for (int tick = 0; tick < arrivals.Length; tick++)
{
    for (int i = 0; i < arrivals[tick]; i++) urgent.Enqueue(++nextId);

    // Snapshot eligible retries before any sends. A rejection waits at least one tick.
    int retry = Math.Min(retryLimit, retries.Count);
    int reserved = Math.Min(bulkFloor, bulk.Count);
    int fresh = Math.Min(urgent.Count, quota - reserved - retry);
    int campaign = Math.Min(bulk.Count, quota - fresh - retry);

    for (int i = 0; i < fresh; i++) TryCode(urgent.Dequeue());
    for (int i = 0; i < retry; i++) TryCode(retries.Dequeue());
    for (int i = 0; i < campaign; i++) bulk.Dequeue();
    bulkSent += campaign;
    trace.Add((fresh, campaign, retry));
    Console.WriteLine($"{tick + 1,6} {fresh,6} {campaign,5} {retry,6} {urgent.Count,15} {bulk.Count,13}");
}

Check(trace.All(t => t.Fresh + t.Bulk + t.Retry <= quota), "No window exceeds the account cap");
Check(trace[0] == (8, 2, 0) && trace[1] == (7, 2, 1), "Bulk keeps two slots during the surge");
Check(trace[2] == (2, 7, 1) && bulkSent == 15, "Bulk borrows spare capacity");
Check(trace.All(t => t.Retry <= retryLimit) && attempts[2] == 2 && accepted.Contains(2),
    "A transient rejection recovers within the retry budget");
Check(attempts[1] == maxAttempts && failed.SequenceEqual(new[] { 1 }) && retries.Count == 0,
    "A persistent rejection stops after three total attempts");
Check(urgent.Count == 0 && accepted.Distinct().Count() == 16, "Sixteen unique codes accepted");

static void Check(bool ok, string name)
{
    if (!ok) throw new InvalidOperationException(name);
    Console.WriteLine("PASS " + name);
}
