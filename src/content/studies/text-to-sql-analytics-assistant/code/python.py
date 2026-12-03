# Schema retrieval, a validation gate for generated SQL, and a result sanity check, in Python.
# The catalog, the cost estimates and the totals are a toy example, not measurements.
QUESTION = "revenue by region last month"
TOKENS_PER_TABLE = 240  # 20 columns at about 12 tokens each, with descriptions
CATALOG = {
    "orders": "revenue order amount month customer",
    "customers": "customer region segment signup",
    "products": "product category price",
    "web_events": "session page visit month",
    "employees": "employee salary department",
    "refunds": "refund order amount month",
}
NEEDED = ["orders", "customers"]  # the tables a correct query has to use


def rank(question):
    words = set(question.split(" "))
    scored = sorted((-len(words & set(kw.split(" "))), name) for name, kw in CATALOG.items())
    return [name for _, name in scored]


ranked = rank(QUESTION)
full = len(CATALOG) * TOKENS_PER_TABLE
print(f"full schema: {len(CATALOG)} tables, {full} tokens")
for k in (1, 2, 3):
    picks = ranked[:k]
    tokens = k * TOKENS_PER_TABLE
    missing = [t for t in NEEDED if t not in picks]
    print(f"top-{k}: {', '.join(picks)}; {tokens} tokens ({tokens * 100 // full}% of the schema); missing: {', '.join(missing) if missing else 'none'}")

# Validation: one statement, read-only, allow-listed tables, then the EXPLAIN estimate against a limit.
ALLOWED = {"orders", "customers", "products", "web_events", "refunds"}
LIMIT_GB = 50
ESTIMATE_GB = {"q1": 4, "q4": 900}  # what EXPLAIN would report for the queries that reach that step
QUERIES = [
    ("q1", "SELECT region, SUM(amount) FROM orders JOIN customers ON orders.customer_id = customers.id GROUP BY region"),
    ("q2", "DELETE FROM orders WHERE amount < 0"),
    ("q3", "SELECT * FROM salaries"),
    ("q4", "SELECT * FROM orders JOIN web_events ON 1 = 1"),
    ("q5", "SELECT region FROM orders; DROP TABLE orders"),
]


def validate(qid, sql):
    if ";" in sql:
        return "more than one statement"
    tokens = sql.split(" ")
    if tokens[0].lower() not in ("select", "with"):
        return "not read-only"
    for i in range(len(tokens) - 1):
        if tokens[i].lower() in ("from", "join") and tokens[i + 1].lower() not in ALLOWED:
            return f"table {tokens[i + 1]} is not allowed"
    gb = ESTIMATE_GB[qid]
    if gb > LIMIT_GB:
        return f"estimated {gb} GB is over the {LIMIT_GB} GB limit"
    return None


accepted = 0
for qid, sql in QUERIES:
    reason = validate(qid, sql)
    if reason is None:
        accepted += 1
        print(f"{qid}: accepted, estimated {ESTIMATE_GB[qid]} GB")
    else:
        print(f"{qid}: rejected, {reason}")
print(f"accepted {accepted} of {len(QUERIES)} queries")

# Result sanity check: the regions must add up to the approved metric's total, within 1 percent.
METRIC_TOTAL = 1200000
for label, rows in (("run 1", [700000, 300000, 200000]), ("run 2", [700000, 300000, 350000])):
    total = sum(rows)
    diff = abs(total - METRIC_TOTAL)
    tenths = diff * 1000 // METRIC_TOTAL
    verdict = "ok" if diff * 100 <= METRIC_TOTAL else "flagged"
    print(f"{label}: regions sum to {total} against the metric total {METRIC_TOTAL}, {tenths // 10}.{tenths % 10}% apart: {verdict}")
