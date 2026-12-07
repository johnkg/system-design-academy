// Data ownership: services reading each other's tables, or going through the owner's API.
// Look for: how many services must change in the same release when a column changes, and how many calls one "join" costs.
// Under a stable contract the owner absorbs a storage change in its own mapping. A deliberate contract change is a separate, versioned decision.
// All numbers are toy numbers for one invented shop, not measurements.
using System;
using System.Collections.Generic;
using System.Linq;

// A reader is (service, known to the table's owner, columns it reads as "table.column").
var readers = new List<(string Name, bool Known, string[] Columns)>
{
    ("Billing", true, new[] { "orders.total", "orders.status", "customers.email" }),
    ("Shipping", true, new[] { "orders.status", "orders.customer_id", "customers.name" }),
    ("Notifications", false, new[] { "customers.email", "customers.name", "orders.status" }),
    ("Reporting", false, new[] { "orders.status", "orders.total", "customers.tier", "products.price" }),
    ("Checkout", true, new[] { "products.price", "customers.tier" }),
};
var changes = new[]
{
    ("rename customers.email", "customers.email"),
    ("split orders.status into two columns", "orders.status"),
    ("change the type of products.price", "products.price"),
    ("move customers.tier to another table", "customers.tier"),
};

// Shared tables: every reader of the column must change in the same release.
// Owner API with a stable contract: the owner edits its own mapping and no other service changes.
List<(string Name, bool Known, string[] Columns)> Affected(string column, bool shared) =>
    shared ? readers.Where(r => r.Columns.Contains(column)).ToList() : new();

foreach (var (label, shared) in new[] { ("Shared tables", true), ("Owner APIs, contract kept stable", false) })
{
    Console.WriteLine($"== {label}");
    int broken = 0, unwarned = 0;
    for (int i = 0; i < changes.Length; i++)
    {
        var hit = Affected(changes[i].Item2, shared);
        int unknown = hit.Count(r => !r.Known);
        var names = hit.Count == 0 ? "none" : string.Join(", ", hit.Select(r => r.Name));
        Console.WriteLine($"  C{i + 1} {changes[i].Item1}: {hit.Count} other services must change ({names}); not known to the owner {unknown}");
        broken += hit.Count; unwarned += unknown;
    }
    Console.WriteLine($"  four changes: {broken} services edited in the same release, {unwarned} of them not known to the owner");
}

// One page of orders with the customer name and the product title of each line.
const int orders = 20, lines = 3, msPerCall = 5, eventsPerSecond = 5, lagSeconds = 2;
var strategies = new[]
{
    ("Shared tables, one SQL join", 1, 1, 0),
    ("Owner APIs, one call per item", 1 + orders + orders * lines, 1 + orders + orders * lines, 0),
    ("Owner APIs, batched", 3, 2, 0), // orders first, then customers and products together
    ("Read model filled by events", 1, 1, eventsPerSecond * lagSeconds),
};
Console.WriteLine($"== One page of {orders} orders with {lines} lines each, {msPerCall} ms per call");
foreach (var (name, calls, rounds, stale) in strategies)
    Console.WriteLine($"  {name}: {calls} calls, {rounds * msPerCall} ms, up to {stale} stale rows");
