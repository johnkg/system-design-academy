// Without the pattern: every request builds its own client for the tenant.
// Nothing remembers that a client for this tenant already exists.
using System;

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

class Program
{
    static void Main()
    {
        var requests = new[] { "acme", "globex", "acme", "initech", "globex", "acme" };
        foreach (var tenant in requests)
        {
            var client = new TenantClient(tenant);
            Console.WriteLine($"request for {tenant}: client #{client.Id}");
        }
        Console.WriteLine($"clients created: {TenantClient.Created} for 3 tenants");
    }
}
