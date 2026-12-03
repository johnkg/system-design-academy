// Schema retrieval, a validation gate for generated SQL, and a result sanity check, in JavaScript.
// The catalog, the cost estimates and the totals are a toy example, not measurements.
const QUESTION = "revenue by region last month";
const TOKENS_PER_TABLE = 240; // 20 columns at about 12 tokens each, with descriptions
const CATALOG = {
  orders: "revenue order amount month customer",
  customers: "customer region segment signup",
  products: "product category price",
  web_events: "session page visit month",
  employees: "employee salary department",
  refunds: "refund order amount month",
};
const NEEDED = ["orders", "customers"]; // the tables a correct query has to use

function rank(question) {
  const words = new Set(question.split(" "));
  const scored = Object.entries(CATALOG).map(([name, kw]) => ({ name, score: kw.split(" ").filter((w) => words.has(w)).length }));
  scored.sort((a, b) => b.score - a.score || (a.name < b.name ? -1 : 1));
  return scored.map((s) => s.name);
}

const ranked = rank(QUESTION);
const names = Object.keys(CATALOG);
const full = names.length * TOKENS_PER_TABLE;
console.log(`full schema: ${names.length} tables, ${full} tokens`);
for (const k of [1, 2, 3]) {
  const picks = ranked.slice(0, k);
  const tokens = k * TOKENS_PER_TABLE;
  const missing = NEEDED.filter((t) => !picks.includes(t));
  console.log(`top-${k}: ${picks.join(", ")}; ${tokens} tokens (${Math.floor((tokens * 100) / full)}% of the schema); missing: ${missing.length ? missing.join(", ") : "none"}`);
}

// Validation: one statement, read-only, allow-listed tables, then the EXPLAIN estimate against a limit.
const ALLOWED = new Set(["orders", "customers", "products", "web_events", "refunds"]);
const LIMIT_GB = 50;
const ESTIMATE_GB = { q1: 4, q4: 900 }; // what EXPLAIN would report for the queries that reach that step
const QUERIES = [
  ["q1", "SELECT region, SUM(amount) FROM orders JOIN customers ON orders.customer_id = customers.id GROUP BY region"],
  ["q2", "DELETE FROM orders WHERE amount < 0"],
  ["q3", "SELECT * FROM salaries"],
  ["q4", "SELECT * FROM orders JOIN web_events ON 1 = 1"],
  ["q5", "SELECT region FROM orders; DROP TABLE orders"],
];

function validate(qid, sql) {
  if (sql.includes(";")) return "more than one statement";
  const tokens = sql.split(" ");
  if (!["select", "with"].includes(tokens[0].toLowerCase())) return "not read-only";
  for (let i = 0; i < tokens.length - 1; i++) {
    if (["from", "join"].includes(tokens[i].toLowerCase()) && !ALLOWED.has(tokens[i + 1].toLowerCase())) return `table ${tokens[i + 1]} is not allowed`;
  }
  const gb = ESTIMATE_GB[qid];
  if (gb > LIMIT_GB) return `estimated ${gb} GB is over the ${LIMIT_GB} GB limit`;
  return null;
}

let accepted = 0;
for (const [qid, sql] of QUERIES) {
  const reason = validate(qid, sql);
  if (reason === null) {
    accepted++;
    console.log(`${qid}: accepted, estimated ${ESTIMATE_GB[qid]} GB`);
  } else {
    console.log(`${qid}: rejected, ${reason}`);
  }
}
console.log(`accepted ${accepted} of ${QUERIES.length} queries`);

// Result sanity check: the regions must add up to the approved metric's total, within 1 percent.
const METRIC_TOTAL = 1200000;
for (const [label, rows] of [["run 1", [700000, 300000, 200000]], ["run 2", [700000, 300000, 350000]]]) {
  const total = rows.reduce((a, b) => a + b, 0);
  const diff = Math.abs(total - METRIC_TOTAL);
  const tenths = Math.floor((diff * 1000) / METRIC_TOTAL);
  const verdict = diff * 100 <= METRIC_TOTAL ? "ok" : "flagged";
  console.log(`${label}: regions sum to ${total} against the metric total ${METRIC_TOTAL}, ${Math.floor(tenths / 10)}.${tenths % 10}% apart: ${verdict}`);
}
