// Monitor Object in C#. System.Threading.Monitor is a built-in monitor: lock takes Monitor.Enter and Exit,
// Monitor.Wait gives the lock up and waits, Monitor.PulseAll wakes the waiters. This demo calls the object from
// one thread in a fixed order so the output never changes, and a buyer that must wait is queued by name
// instead of blocking. The lock is real; the demo does not prove thread safety, it shows the structure.
using System;
using System.Collections.Generic;
using System.Threading;

public static class Program
{
    public static void Main()
    {
        var counter = new TicketCounter(1);
        counter.Buy("A");
        counter.Buy("B");
        counter.Refill(2);
        Console.WriteLine($"sold 2 tickets of 3 supplied ({counter.Left} left)");
    }
}

public class TicketCounter // The monitor object: state, lock and condition live together
{
    private int _tickets; // Shared state, reachable only through the methods below
    private readonly object _monitorLock = new(); // The monitor lock; the condition is signalled on it
    private readonly Queue<string> _waiting = new();

    public TicketCounter(int tickets) => _tickets = tickets;

    public void Buy(string name) // Synchronized method: holds the monitor lock for its whole body
    {
        lock (_monitorLock)
        {
            if (_tickets == 0)
            {
                _waiting.Enqueue(name); // a real buyer would call Monitor.Wait(_monitorLock) here
                Console.WriteLine($"{name} must wait (0 left)");
                return;
            }
            _tickets -= 1;
            Console.WriteLine($"{name} bought ({_tickets} left)");
        }
    }

    public void Refill(int count) // Synchronized method that changes the state and signals the condition
    {
        lock (_monitorLock)
        {
            _tickets += count;
            Console.WriteLine($"refilled {count} ({_tickets} left)");
            Monitor.PulseAll(_monitorLock); // wakes real waiters; here the queue below plays their part
            while (_waiting.Count > 0 && _tickets > 0) // each woken buyer re-checks the state
            {
                string name = _waiting.Dequeue();
                _tickets -= 1;
                Console.WriteLine($"{name} woken, bought ({_tickets} left)");
            }
        }
    }

    public int Left { get { lock (_monitorLock) return _tickets; } }
}
