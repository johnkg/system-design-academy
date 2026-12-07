// Data ownership: services reading each other's tables, or going through the owner's API.
// Look for: how many services must change in the same release when a column changes, and how many calls one "join" costs.
// Under a stable contract the owner absorbs a storage change in its own mapping. A deliberate contract change is a separate, versioned decision.
// All numbers are toy numbers for one invented shop, not measurements.
// A reader is [service, known to the table's owner, columns it reads as "table.column"].
const READERS = [
  ["Billing", true, ["orders.total", "orders.status", "customers.email"]],
  ["Shipping", true, ["orders.status", "orders.customer_id", "customers.name"]],
  ["Notifications", false, ["customers.email", "customers.name", "orders.status"]],
  ["Reporting", false, ["orders.status", "orders.total", "customers.tier", "products.price"]],
  ["Checkout", true, ["products.price", "customers.tier"]],
];
const CHANGES = [
  ["rename customers.email", "customers.email"],
  ["split orders.status into two columns", "orders.status"],
  ["change the type of products.price", "products.price"],
  ["move customers.tier to another table", "customers.tier"],
];

// Shared tables: every reader of the column must change in the same release.
// Owner API with a stable contract: the owner edits its own mapping and no other service changes.
function affected(column, shared) {
  return shared ? READERS.filter((r) => r[2].includes(column)) : [];
}

for (const [label, shared] of [["Shared tables", true], ["Owner APIs, contract kept stable", false]]) {
  console.log(`== ${label}`);
  let broken = 0, unwarned = 0;
  CHANGES.forEach(([text, column], i) => {
    const hit = affected(column, shared);
    const unknown = hit.filter((r) => !r[1]).length;
    console.log(`  C${i + 1} ${text}: ${hit.length} other services must change (${hit.map((r) => r[0]).join(", ") || "none"}); not known to the owner ${unknown}`);
    broken += hit.length; unwarned += unknown;
  });
  console.log(`  four changes: ${broken} services edited in the same release, ${unwarned} of them not known to the owner`);
}

// One page of orders with the customer name and the product title of each line.
const ORDERS = 20, LINES = 3, MS_PER_CALL = 5, EVENTS_PER_SECOND = 5, LAG_SECONDS = 2;
const STRATEGIES = [
  ["Shared tables, one SQL join", 1, 1, 0],
  ["Owner APIs, one call per item", 1 + ORDERS + ORDERS * LINES, 1 + ORDERS + ORDERS * LINES, 0],
  ["Owner APIs, batched", 3, 2, 0], // orders first, then customers and products together
  ["Read model filled by events", 1, 1, EVENTS_PER_SECOND * LAG_SECONDS],
];
console.log(`== One page of ${ORDERS} orders with ${LINES} lines each, ${MS_PER_CALL} ms per call`);
for (const [name, calls, rounds, stale] of STRATEGIES) {
  console.log(`  ${name}: ${calls} calls, ${rounds * MS_PER_CALL} ms, up to ${stale} stale rows`);
}
