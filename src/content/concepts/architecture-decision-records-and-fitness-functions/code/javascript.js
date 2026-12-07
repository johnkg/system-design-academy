// Architecture fitness function: a dependency graph with layer rules, checked on every change.
// Look for: which added edges each rule rejects, and how violations pile up over 12 weeks with and without the check.
// Modules sit in rings. A module may depend on its own ring or a lower one (rule "layer"), and no edge may sit on a cycle (rule "cycle").
// The numbers are toy values chosen to show the mechanics, not measurements.
const RING = { orders_api: 3, admin_ui: 3, sql_store: 3, mail_client: 3, checkout: 2, reporting: 2, order: 1, pricing: 1 };
const BASE = [
  ["orders_api", "checkout"], ["admin_ui", "reporting"], ["checkout", "order"], ["checkout", "pricing"],
  ["reporting", "order"], ["pricing", "order"], ["sql_store", "order"], ["mail_client", "order"],
];
// One proposed change per week: a new dependency from -> to.
const WEEKLY = [
  ["orders_api", "order"], ["pricing", "sql_store"], ["admin_ui", "checkout"], ["checkout", "orders_api"],
  ["reporting", "pricing"], ["order", "pricing"], ["mail_client", "pricing"], ["order", "mail_client"],
  ["sql_store", "pricing"], ["reporting", "sql_store"], ["checkout", "reporting"], ["pricing", "checkout"],
];
const MODES = [["no check", []], ["layer rule", ["layer"]], ["layer + cycle rules", ["layer", "cycle"]]];

function reaches(edges, from, to) {
  const seen = new Set([from]);
  const todo = [from];
  while (todo.length) {
    const n = todo.pop();
    if (n === to) return true;
    for (const [a, b] of edges) if (a === n && !seen.has(b)) { seen.add(b); todo.push(b); }
  }
  return false;
}
// The rules an edge breaks, judged against all edges present.
function broken(edges, [a, b]) {
  const r = [];
  if (RING[b] > RING[a]) r.push("layer");
  if (reaches(edges, b, a)) r.push("cycle");
  return r;
}
function violations(edges) { return edges.filter((e) => broken(edges, e).length > 0).length; }

console.log(`baseline: ${BASE.length} edges, ${violations(BASE)} violations`);
for (const e of [["pricing", "sql_store"], ["order", "pricing"], ["checkout", "orders_api"], ["orders_api", "order"]]) {
  const withIt = [...BASE, e];
  console.log(`add ${e[0]} -> ${e[1]}: breaks [${broken(withIt, e).join(", ") || "nothing"}], graph violations ${violations(withIt)}`);
}

for (const [name, rules] of MODES) {
  let edges = [...BASE];
  let blocked = 0;
  const series = [];
  WEEKLY.forEach((e) => {
    const trial = [...edges, e];
    if (broken(trial, e).some((r) => rules.includes(r))) blocked++; // the check fails the change, so the edge never merges
    else edges = trial;
    series.push(violations(edges));
  });
  console.log(`${name}: violations by week ${series.join(" ")}; blocked ${blocked}; edges ${edges.length}`);
}
