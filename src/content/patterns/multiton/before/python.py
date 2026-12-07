# Without the pattern: every request builds its own client for the tenant.
# Nothing remembers that a client for this tenant already exists.

created = 0


class TenantClient:
    def __init__(self, tenant):
        global created
        created += 1
        self.tenant = tenant
        self.id = created


requests = ["acme", "globex", "acme", "initech", "globex", "acme"]
for tenant in requests:
    client = TenantClient(tenant)
    print(f"request for {tenant}: client #{client.id}")
print(f"clients created: {created} for 3 tenants")
