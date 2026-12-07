// Without the pattern: every request builds its own client for the tenant.
// Nothing remembers that a client for this tenant already exists.

let created = 0;

class TenantClient {
  constructor(tenant) {
    this.tenant = tenant;
    this.id = ++created;
  }
}

const requests = ["acme", "globex", "acme", "initech", "globex", "acme"];
for (const tenant of requests) {
  const client = new TenantClient(tenant);
  console.log(`request for ${tenant}: client #${client.id}`);
}
console.log(`clients created: ${created} for 3 tenants`);
