"""Run python3 stock_lab.py. Only the Python standard library is needed."""
import sqlite3

# Two logical clients, one fixed interleaving of separate autocommit statements.
# The version is maintained by our code, unlike SQL Server rowversion.
db = sqlite3.connect(":memory:", isolation_level=None)
db.execute("CREATE TABLE bins(id INTEGER PRIMARY KEY, stock INTEGER, version INTEGER)")
db.execute("INSERT INTO bins VALUES (1, 10, 0)")


def read():
    return db.execute("SELECT stock, version FROM bins WHERE id = 1").fetchone()


def reserve(snapshot, units, guarded):
    stock, version = snapshot
    if stock < units:
        return 0
    sql = "UPDATE bins SET stock = ?, version = version + 1 WHERE id = 1"
    args = [stock - units]
    if guarded:
        sql += " AND version = ?"
        args.append(version)
    return db.execute(sql, args).rowcount


def check(actual, expected):
    if actual != expected:
        raise RuntimeError(f"Expected {expected}, got {actual}")


for guarded in (False, True):
    db.execute("UPDATE bins SET stock = 10, version = 0 WHERE id = 1")
    a = read()
    b = read()
    check(reserve(a, 3, guarded), 1)
    changed = reserve(b, 4, guarded)
    print("Guarded" if guarded else "Naive", "B rows:", changed, "stock:", read()[0])
    if not guarded:
        check((changed, read()), (1, (6, 2)))
        continue
    check((changed, read()), (0, (7, 1)))
    # Re-read and recheck availability before one bounded retry.
    check(reserve(read(), 4, True), 1)
    check(read(), (3, 2))
    print("After retry: stock 3, version 2")
    check(reserve(read(), 4, True), 0)
    check(read(), (3, 2))

db.close()
print("PASS: lost update, conflict, retry and insufficient stock")
