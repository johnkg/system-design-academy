// Event storming toy model: group domain events by the facts they touch. Invented shop, no randomness.
const events = [
  ['Item Added to Cart', ['cart', 'price', 'catalog']],
  ['Cart Checked Out', ['cart', 'price', 'catalog', 'order']],
  ['Order Placed', ['order', 'customer', 'price']],
  ['Stock Reserved', ['stock', 'warehouse', 'order']],
  ['Payment Captured', ['payment', 'invoice', 'customer']],
  ['Invoice Issued', ['invoice', 'payment', 'customer']],
  ['Order Packed', ['stock', 'warehouse', 'shipment', 'order']],
  ['Parcel Shipped', ['shipment', 'address', 'warehouse', 'order']],
  ['Parcel Delivered', ['shipment', 'address', 'order']],
  ['Return Requested', ['order', 'shipment', 'refund']],
  ['Refund Issued', ['refund', 'payment', 'invoice', 'customer']],
  ['Price Changed', ['price', 'catalog']],
];

const shared = (a, b) => a.filter((fact) => b.includes(fact)).length;

// Two events join the same boundary when they share at least `threshold` facts (single linkage).
function group(threshold) {
  const parent = events.map((_, i) => i);
  const find = (i) => (parent[i] === i ? i : (parent[i] = find(parent[i])));
  for (let i = 0; i < events.length; i++) {
    for (let j = i + 1; j < events.length; j++) {
      if (shared(events[i][1], events[j][1]) >= threshold) parent[find(j)] = find(i);
    }
  }
  return events.map((_, i) => find(i));
}

for (const threshold of [1, 2, 3, 4]) {
  const roots = group(threshold);
  const order = [...new Set(roots)];
  // A hand-off is a step in time order where the next event belongs to a different boundary.
  let handoffs = 0;
  for (let i = 0; i + 1 < events.length; i++) if (roots[i] !== roots[i + 1]) handoffs++;
  console.log(`threshold ${threshold}: ${order.length} boundaries, ${handoffs} hand-offs`);
  if (threshold === 2 || threshold === 3) {
    order.forEach((root, n) => {
      const names = events.filter((_, i) => roots[i] === root).map((e) => e[0]);
      console.log(`  B${n + 1}: ${names.join(', ')}`);
    });
  }
}

// The same fact can be shared by many events: count how many events touch each fact.
const touches = {};
for (const [, facts] of events) for (const fact of facts) touches[fact] = (touches[fact] || 0) + 1;
const busiest = Object.entries(touches).sort((a, b) => b[1] - a[1] || (a[0] < b[0] ? -1 : 1)).slice(0, 3);
console.log(`facts touched by most events: ${busiest.map(([fact, n]) => `${fact} ${n}`).join(', ')}`);
