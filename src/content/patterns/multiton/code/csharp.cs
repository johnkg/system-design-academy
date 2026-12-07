// Multiton in C#: a registry that holds exactly one client per tenant key.
// The race demo at the end is a single-threaded simulation, not real threads: a tiny scheduler
// replays a fixed order of steps, so the output is the same on every run.
// With real threads use ConcurrentDictionary.GetOrAdd (with Lazy<T> values if creation is costly).
using System;
using System.Collections.Generic;

class TenantClient
{
    public static int Created = 0;
    public string Tenant { get; }
    public int Id { get; }

    public TenantClient(string tenant)
    {
        Tenant = tenant;
        Id = ++Created;
    }
}

static class TenantClients
{
    private static readonly Dictionary<string, TenantClient> Instances = new(); // Global state

    public static TenantClient Get(string tenant)
    {
        if (!Instances.ContainsKey(tenant))
        {
            Instances[tenant] = new TenantClient(tenant);
        }
        return Instances[tenant];
    }

    public static int Size => Instances.Count;

    // Without a way to remove entries the registry only grows
    public static bool Evict(string tenant) => Instances.Remove(tenant);
}

class Program
{
    static void Simulate(string label, (string Who, string Step)[] order)
    {
        var store = new Dictionary<string, int>();
        var seen = new Dictionary<string, bool>();
        int made = 0;

        void Create(string who)
        {
            made++;
            store["acme"] = made;
            Console.WriteLine($"  {who} creates client #{made}");
        }

        foreach (var (who, step) in order)
        {
            if (step == "check")
            {
                seen[who] = store.ContainsKey("acme");
                Console.WriteLine($"  {who} checks: {(seen[who] ? "found" : "missing")}");
            }
            else if (step == "create")
            {
                if (!seen[who]) Create(who);
            }
            else if (!store.ContainsKey("acme")) // One indivisible step, as a lock would make it
            {
                Create(who);
            }
            else
            {
                Console.WriteLine($"  {who} finds client #{store["acme"]}");
            }
        }
        Console.WriteLine($"{label}: {made} clients for tenant acme");
    }

    static void Main()
    {
        var requests = new[] { "acme", "globex", "acme", "initech", "globex", "acme" };
        foreach (var tenant in requests)
        {
            var client = TenantClients.Get(tenant);
            Console.WriteLine($"request for {tenant}: client #{client.Id}");
        }
        Console.WriteLine($"clients created: {TenantClient.Created} for {TenantClients.Size} tenants");

        TenantClients.Evict("globex");
        Console.WriteLine($"evicted globex, registry size {TenantClients.Size}");
        Console.WriteLine($"request for globex: client #{TenantClients.Get("globex").Id}");

        // Race demo: "check, then create" as two separate steps lets two callers both create.
        Simulate("separate steps", new[] { ("A", "check"), ("B", "check"), ("A", "create"), ("B", "create") });
        Simulate("one atomic step", new[] { ("A", "get-or-create"), ("B", "get-or-create") });
    }
}
