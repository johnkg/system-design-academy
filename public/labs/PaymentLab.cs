// PaymentLab.cs | .NET 10 SDK | dotnet run --file PaymentLab.cs
// Fictional single merchant, USD cents, one charge per order. No network or packages.
// Predict the capture count after each step. Change the final fault to LoseReply
// and explain why the missing-request test then fails.
using System;
using System.Collections.Generic;

var provider = new SimulatedProvider();
var checkout = new Checkout(provider);
var first = new Payment("order-1", "attempt-A", 2500);

Check(checkout.Pay(first, Fault.LoseReply) == Result.Pending && provider.Count == 1,
    "The provider captured but checkout lost the reply");
Check(checkout.Pay(first) == Result.Pending && provider.Submissions == 1,
    "Duplicate while pending does not resubmit");
Check(checkout.Pay(first with { Cents = 3500 }) == Result.Conflict,
    "A key cannot silently change its payload");
Check(checkout.Pay(first with { Key = "attempt-B" }) == Result.Conflict,
    "A second tab cannot start another attempt for the order");
Check(checkout.Reconcile(first.Key) == Result.Paid && checkout.Pay(first) == Result.Paid,
    "Lookup recovers the receipt and a later duplicate returns the saved result");
var receipt = provider.Lookup(first.Key);
Check(receipt != null && provider.Submit(first, Fault.None) == receipt && provider.Count == 1,
    "Even a worker replay returns the original provider receipt within retention");

var second = new Payment("order-2", "attempt-C", 900);
Check(checkout.Pay(second, Fault.DropRequest) == Result.Pending &&
      checkout.Reconcile(second.Key) == Result.Pending && provider.Count == 1,
    "A missing lookup is inconclusive, so the second order stays pending");
Console.WriteLine("All checks passed. Simulated captures: " + provider.Count);

static void Check(bool ok, string message)
{
    if (!ok) throw new InvalidOperationException(message);
    Console.WriteLine("PASS " + message);
}

enum Fault { None, LoseReply, DropRequest }
enum Result { Pending, Paid, Conflict }
record Payment(string Order, string Key, int Cents);
record Receipt(string Id, Payment Payment);

class Checkout(SimulatedProvider provider)
{
    // Sequential memory store only. Real workers need durable atomic claims
    // on both key and order, plus a recovery path after a process crash.
    readonly Dictionary<string, Payment> attempts = new();
    readonly Dictionary<string, string> orders = new();
    readonly Dictionary<string, Receipt> paid = new();

    public Result Pay(Payment request, Fault fault = Fault.None)
    {
        if (attempts.TryGetValue(request.Key, out var original))
        {
            if (original != request) return Result.Conflict;
            return paid.ContainsKey(request.Key) ? Result.Paid : Result.Pending;
        }
        if (!orders.TryAdd(request.Order, request.Key)) return Result.Conflict;
        attempts.Add(request.Key, request);
        try
        {
            paid.Add(request.Key, provider.Submit(request, fault));
            return Result.Paid;
        }
        catch (TimeoutException) { return Result.Pending; }
    }

    public Result Reconcile(string key)
    {
        if (paid.ContainsKey(key)) return Result.Paid;
        var receipt = provider.Lookup(key);
        if (receipt == null) return Result.Pending;
        if (receipt.Payment != attempts[key]) return Result.Conflict;
        paid.Add(key, receipt);
        return Result.Paid;
    }
}

class SimulatedProvider
{
    // Keys never expire here. Never assume this after a real provider's retention window.
    readonly Dictionary<string, Receipt> captures = new();
    public int Count => captures.Count;
    public int Submissions { get; private set; }
    public Receipt? Lookup(string key) => captures.GetValueOrDefault(key);

    public Receipt Submit(Payment request, Fault fault)
    {
        Submissions++;
        if (fault == Fault.DropRequest) throw new TimeoutException();
        if (!captures.TryGetValue(request.Key, out var receipt))
        {
            receipt = new Receipt("capture-" + (Count + 1), request);
            captures.Add(request.Key, receipt);
        }
        if (receipt.Payment != request) throw new InvalidOperationException("Key conflict");
        if (fault == Fault.LoseReply) throw new TimeoutException();
        return receipt;
    }
}
