# Identity Map in Python. One session, one object per row.


class Database:  # Data store: counts how often it is asked for a row
    def __init__(self) -> None:
        self.rows = {1: {"name": "Ada", "balance": 100}}
        self.queries = 0

    def read(self, id: int) -> dict:
        self.queries += 1
        return dict(self.rows[id])

    def write(self, id: int, row: dict) -> None:
        self.rows[id] = row


class Session:  # One unit of work: it owns the identity map, and dies with it
    def __init__(self, db: Database) -> None:
        self.db = db
        self._loaded: dict[int, dict] = {}  # id -> the one object for that row, in this session only

    def get(self, id: int) -> dict:
        if id not in self._loaded:  # only a miss reaches the database
            self._loaded[id] = {"id": id, **self.db.read(id)}
        return self._loaded[id]

    def save(self) -> None:  # writes every loaded object back
        for id, obj in self._loaded.items():
            self.db.write(id, {"name": obj["name"], "balance": obj["balance"]})


db = Database()
session = Session(db)
a = session.get(1)
b = session.get(1)
print(f"Same object in one session: {str(a is b).lower()}")

other = Session(db)  # another session has its own map
c = other.get(1)
print(f"Same object across sessions: {str(a is c).lower()}")

a["balance"] += 50  # a deposit
b["balance"] -= 30  # a withdrawal: the same object, so both edits count
session.save()
print(f"Queries: {db.queries}")
print(f"Saved balance: {db.rows[1]['balance']}")
print(f"Other session still sees: {other.get(1)['balance']}")  # stale until it reloads
