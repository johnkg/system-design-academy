// .NET 10 SDK: dotnet run --file ChatLab.cs
// One sender and one conversation. A stable client ID identifies a send,
// while the server sequence identifies its position in replay.
using System;
using System.Collections.Generic;
using System.Linq;

var history = new List<Message>();
var sends = new Dictionary<string, Message>();
var device = new Device();

Message Send(string id, string text)
{
    if (sends.TryGetValue(id, out var prior))
    {
        if (prior.Text != text) throw new InvalidOperationException("Conflicting retry");
        return prior;
    }
    var item = new Message(history.Count + 1, text);
    history.Add(item);
    sends.Add(id, item);
    return item;
}

var first = Send("phone-a", "OK");
device.Receive(first);
Check(Send("phone-a", "OK") == first && history.Count == 1, "Lost acknowledgement: retry reuses the send");

// The device goes offline. Another intentional OK has its own ID.
var second = Send("phone-b", "OK");
var third = Send("phone-c", "Meet at noon");
Check(second.Sequence == 2, "Equal text can be a new message");

device.Receive(third); // Live delivery overtakes history on reconnect.
device.Receive(third);
Check(device.Cursor == 1 && device.Visible.Count == 1, "Hold live duplicates behind the gap");

var after = device.Cursor;
foreach (var item in history.Where(m => m.Sequence > after))
    device.Receive(item);
Check(device.Cursor == 3 && device.Visible.SequenceEqual(history), "Replay fills the gap in order");

device.Receive(second);
Check(device.Visible.SequenceEqual(history), "Ignore a late duplicate after replay");

static void Check(bool ok, string name)
{
    if (!ok) throw new InvalidOperationException(name);
    Console.WriteLine("PASS " + name);
}

record Message(int Sequence, string Text);

class Device
{
    readonly Dictionary<int, Message> waiting = new();
    public List<Message> Visible { get; } = new();
    public int Cursor { get; private set; }

    public void Receive(Message item)
    {
        if (item.Sequence <= Cursor) return;
        waiting.TryAdd(item.Sequence, item);
        // Only advance over a contiguous prefix, never to the largest number seen.
        while (waiting.Remove(Cursor + 1, out var next))
        {
            Visible.Add(next);
            Cursor++;
        }
    }
}
