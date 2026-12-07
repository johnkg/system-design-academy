// Multiton in JavaScript: a registry that holds exactly one client per tenant key.
// The race demo at the end is a single-threaded simulation, not real threads: a tiny scheduler
// replays a fixed order of steps, so the output is the same on every run.
// JavaScript runs one thread at a time, so this plain Map is safe unless creation is asynchronous; then store the promise.

let created = 0;

class TenantClient {
  constructor(tenant) {
    this.tenant = tenant;
    this.id = ++created;
  }
}

class TenantClients {
  static #instances = new Map(); // Global state: lives as long as the program

  static get(tenant) {
    if (!TenantClients.#instances.has(tenant)) {
      TenantClients.#instances.set(tenant, new TenantClient(tenant));
    }
    return TenantClients.#instances.get(tenant);
  }

  static get size() { return TenantClients.#instances.size; }

  // Without a way to remove entries the registry only grows
  static evict(tenant) { return TenantClients.#instances.delete(tenant); }
}

const requests = ["acme", "globex", "acme", "initech", "globex", "acme"];
for (const tenant of requests) {
  const client = TenantClients.get(tenant);
  console.log(`request for ${tenant}: client #${client.id}`);
}
console.log(`clients created: ${created} for ${TenantClients.size} tenants`);

TenantClients.evict("globex");
console.log(`evicted globex, registry size ${TenantClients.size}`);
console.log(`request for globex: client #${TenantClients.get("globex").id}`);

// Race demo: "check, then create" as two separate steps lets two callers both create.
function simulate(label, order) {
  const store = new Map();
  const seen = {};
  let made = 0;
  const create = (who) => { made++; store.set("acme", made); console.log(`  ${who} creates client #${made}`); };
  for (const [who, step] of order) {
    if (step === "check") {
      seen[who] = store.has("acme");
      console.log(`  ${who} checks: ${seen[who] ? "found" : "missing"}`);
    } else if (step === "create") {
      if (!seen[who]) create(who);
    } else if (!store.has("acme")) { // One indivisible step, as a lock would make it
      create(who);
    } else {
      console.log(`  ${who} finds client #${store.get("acme")}`);
    }
  }
  console.log(`${label}: ${made} clients for tenant acme`);
}
simulate("separate steps", [["A", "check"], ["B", "check"], ["A", "create"], ["B", "create"]]);
simulate("one atomic step", [["A", "get-or-create"], ["B", "get-or-create"]]);
