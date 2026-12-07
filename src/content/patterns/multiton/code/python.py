# Multiton in Python: a registry that holds exactly one client per tenant key.
# The race demo at the end is a single-threaded simulation, not real threads: a tiny scheduler
# replays a fixed order of steps, so the output is the same on every run.

created = 0


class TenantClient:
    def __init__(self, tenant):
        global created
        created += 1
        self.tenant = tenant
        self.id = created


class TenantClients:
    _instances = {}  # Global state: lives as long as the program

    @classmethod
    def get(cls, tenant):
        if tenant not in cls._instances:
            cls._instances[tenant] = TenantClient(tenant)
        return cls._instances[tenant]

    @classmethod
    def size(cls):
        return len(cls._instances)

    # Without a way to remove entries the registry only grows
    @classmethod
    def evict(cls, tenant):
        return cls._instances.pop(tenant, None) is not None


requests = ["acme", "globex", "acme", "initech", "globex", "acme"]
for tenant in requests:
    client = TenantClients.get(tenant)
    print(f"request for {tenant}: client #{client.id}")
print(f"clients created: {created} for {TenantClients.size()} tenants")

TenantClients.evict("globex")
print(f"evicted globex, registry size {TenantClients.size()}")
print(f"request for globex: client #{TenantClients.get('globex').id}")


# Race demo: "check, then create" as two separate steps lets two callers both create.
def simulate(label, order):
    store = {}
    seen = {}
    made = 0

    def create(who):
        nonlocal made
        made += 1
        store["acme"] = made
        print(f"  {who} creates client #{made}")

    for who, step in order:
        if step == "check":
            seen[who] = "acme" in store
            print(f"  {who} checks: {'found' if seen[who] else 'missing'}")
        elif step == "create":
            if not seen[who]:
                create(who)
        elif "acme" not in store:  # One indivisible step, as a lock would make it
            create(who)
        else:
            print(f"  {who} finds client #{store['acme']}")
    print(f"{label}: {made} clients for tenant acme")


simulate("separate steps", [("A", "check"), ("B", "check"), ("A", "create"), ("B", "create")])
simulate("one atomic step", [("A", "get-or-create"), ("B", "get-or-create")])
