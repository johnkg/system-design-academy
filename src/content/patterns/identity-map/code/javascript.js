// Identity Map in JavaScript. One session, one object per row.

class Database { // Data store: counts how often it is asked for a row
  rows = new Map([[1, { name: "Ada", balance: 100 }]]);
  queries = 0;
  read(id) { this.queries++; return { ...this.rows.get(id) }; }
  write(id, row) { this.rows.set(id, row); }
}

class Session { // One unit of work: it owns the identity map, and dies with it
  #loaded = new Map(); // id -> the one object for that row, in this session only
  constructor(db) { this.db = db; }

  get(id) {
    if (!this.#loaded.has(id)) { // only a miss reaches the database
      this.#loaded.set(id, { id, ...this.db.read(id) });
    }
    return this.#loaded.get(id);
  }

  save() { // writes every loaded object back
    for (const [id, { name, balance }] of this.#loaded) this.db.write(id, { name, balance });
  }
}

const db = new Database();
const session = new Session(db);
const a = session.get(1);
const b = session.get(1);
console.log(`Same object in one session: ${a === b}`);

const other = new Session(db); // another session has its own map
const c = other.get(1);
console.log(`Same object across sessions: ${a === c}`);

a.balance += 50; // a deposit
b.balance -= 30; // a withdrawal: the same object, so both edits count
session.save();
console.log(`Queries: ${db.queries}`);
console.log(`Saved balance: ${db.rows.get(1).balance}`);
console.log(`Other session still sees: ${other.get(1).balance}`); // stale until it reloads
