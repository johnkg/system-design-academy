// Dependency model with toy numbers (not measurements). Failures are assumed independent unless a section says otherwise. No randomness.
const f6 = (x) => x.toFixed(6);
const f8 = (x) => x.toFixed(8);
const f3 = (x) => x.toFixed(3);
const MONTH_MINUTES = 43200; // 30 days

// 1. Availability bounded by hard dependencies: product of availabilities. A soft dependency has a fallback that always works.
const deps = [
  { name: 'identity', a: 0.9995 },
  { name: 'database', a: 0.9995 },
  { name: 'payments', a: 0.999 },
  { name: 'search', a: 0.995 },
  { name: 'recommendations', a: 0.99 },
];
function availability(softNames) {
  return deps.filter((d) => !softNames.includes(d.name)).reduce((p, d) => p * d.a, 1);
}
for (const [label, soft] of [['all 5 hard', []], ['recommendations soft', ['recommendations']], ['recommendations and search soft', ['recommendations', 'search']]]) {
  const a = availability(soft);
  console.log(`${label}: availability ${f6(a)}, downtime ${f3((1 - a) * MONTH_MINUTES)} min per month`);
}
console.log(`weakest dependency alone: ${f6(Math.min(...deps.map((d) => d.a)))}`);

// 2. Tier map: a service may depend only on its own tier or a lower number (tier 0 is the foundation).
const tier = { config: 0, identity: 0, repair: 0, queue: 1, database: 1, checkout: 2, search: 2 };
const baseEdges = [
  ['identity', 'config'], ['repair', 'identity'], ['queue', 'config'], ['database', 'identity'],
  ['checkout', 'database'], ['checkout', 'queue'], ['search', 'database'], ['checkout', 'search'],
];
function reaches(edges, from, to) {
  const seen = new Set([from]);
  const stack = [from];
  while (stack.length) {
    const n = stack.pop();
    if (n === to) return true;
    for (const [a, b] of edges) if (a === n && !seen.has(b)) { seen.add(b); stack.push(b); }
  }
  return false;
}
function check(edges) {
  const bad = edges.filter(([a, b]) => tier[b] > tier[a]).map(([a, b]) => `${a} (tier ${tier[a]}) -> ${b} (tier ${tier[b]})`);
  const cycle = edges.some(([a, b]) => reaches(edges, b, a));
  return `edges ${edges.length}, violations ${bad.length}${bad.length ? ': ' + bad.join('; ') : ''}, cycle ${cycle ? 'yes' : 'no'}`;
}
console.log(`baseline: ${check(baseEdges)}`);
for (const extra of [['search', 'queue'], ['database', 'search'], ['identity', 'database'], ['repair', 'checkout']]) {
  console.log(`add ${extra[0]} -> ${extra[1]}: ${check([...baseEdges, extra])}`);
}

// 3. Correlated failure: two replicas, each failing alone with probability 0.0005, plus a shared cause that takes both down.
for (const shared of [0, 0.0005, 0.002]) {
  const both = 1 - 0.0005 * 0.0005;
  const a = (1 - shared) * both;
  console.log(`shared cause ${shared}: availability ${f8(a)}, downtime ${f3((1 - a) * MONTH_MINUTES)} min per month`);
}
