# Without the pattern: every load builds a new object, even for the same row.

rows = {1: {"name": "Ada", "balance": 100}}
queries = 0


def load(id):
    global queries
    queries += 1
    return {"id": id, **rows[id]}


def save(account):
    rows[account["id"]] = {"name": account["name"], "balance": account["balance"]}


a = load(1)  # one part of the code loads the account
b = load(1)  # another part loads it again: a second object for the same row
print(f"Same object: {str(a is b).lower()}")

a["balance"] += 50  # a deposit
b["balance"] -= 30  # a withdrawal, on the other copy
save(a)
save(b)  # overwrites the deposit
print(f"Queries: {queries}")
print(f"Saved balance: {rows[1]['balance']}")  # 70, but 120 was expected
