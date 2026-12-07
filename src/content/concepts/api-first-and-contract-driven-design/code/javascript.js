// API contract toy model: fixed toy data, no randomness.
const CONSUMERS = [
  ['web', ['id', 'name', 'status', 'total', 'currency']],
  ['mobile', ['id', 'name', 'status', 'total']],
  ['billing', ['id', 'total', 'currency', 'created']],
  ['reports', ['id', 'status', 'total', 'created', 'notes']],
  ['partner', ['id', 'email', 'status', 'total']],
];
const K = CONSUMERS.length;

// 1. Classify proposed changes and count the consumers each would break.
// kind: add is non-breaking; remove, rename, tighten and meaning are breaking.
// A schema diff flags remove, rename and tighten; a changed meaning keeps the same shape, so it is not flagged.
const CHANGES = [
  ['A', 'add optional field discount', 'add', 'discount'],
  ['B', 'remove field notes', 'remove', 'notes'],
  ['C', 'rename total to amount', 'rename', 'total'],
  ['D', 'tighten request field currency to 3 letters', 'tighten', 'currency'],
  ['E', 'total changes from cents to dollars', 'meaning', 'total'],
  ['F', 'add endpoint /orders/export', 'add', 'export'],
];
let breakingCount = 0, brokenTotal = 0;
for (const [id, text, kind, field] of CHANGES) {
  const breaking = kind !== 'add';
  const broken = breaking ? CONSUMERS.filter(([, used]) => used.includes(field)).length : 0;
  const flagged = kind === 'remove' || kind === 'rename' || kind === 'tighten';
  if (breaking) breakingCount++;
  brokenTotal += broken;
  console.log(`change ${id} ${text}: ${breaking ? 'breaking' : 'additive'}, breaks ${broken} of ${K}, schema diff flags: ${flagged ? 'yes' : 'no'}`);
}
console.log(`breaking changes: ${breakingCount} of ${CHANGES.length}, consumer breaks in total: ${brokenTotal}`);

// 2. Finish time in days. Without a contract the clients wait for the backend.
// With a contract and a mock the three teams work at once; each late contract change costs 1 day at the end.
const BACKEND = 8, FRONTEND = 6, MOBILE = 5;
const sequential = BACKEND + Math.max(FRONTEND, MOBILE);
console.log(`sequential: ${sequential} days`);
for (const design of [1, 2, 4]) {
  for (const late of [0, 2, 4]) {
    const parallel = design + Math.max(BACKEND, FRONTEND, MOBILE) + late;
    console.log(`contract ${design} days, late changes ${late}: parallel ${parallel} days, saves ${sequential - parallel}`);
  }
}

// 3. Drift check: compare what the implementation returned with the contract.
const contract = [['id', 'int'], ['total', 'int'], ['status', 'string'], ['created', 'string']];
const observed = [['id', 'int'], ['total', 'string'], ['status', 'string'], ['extra', 'string']];
const seen = new Map(observed);
const known = new Set(contract.map(([n]) => n));
let drift = 0;
for (const [name, type] of contract) {
  if (!seen.has(name)) { console.log(`drift: ${name} missing`); drift++; }
  else if (seen.get(name) !== type) { console.log(`drift: ${name} expected ${type} got ${seen.get(name)}`); drift++; }
}
for (const [name] of observed) {
  if (!known.has(name)) { console.log(`drift: ${name} undeclared`); drift++; }
}
console.log(`drift findings: ${drift}`);
