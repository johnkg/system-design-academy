// Without the pattern: every load builds a new object, even for the same row.

const rows = new Map([[1, { name: "Ada", balance: 100 }]]);
let queries = 0;

function load(id) { queries++; return { id, ...rows.get(id) }; }
function save(account) { rows.set(account.id, { name: account.name, balance: account.balance }); }

const a = load(1); // one part of the code loads the account
const b = load(1); // another part loads it again: a second object for the same row
console.log(`Same object: ${a === b}`);

a.balance += 50; // a deposit
b.balance -= 30; // a withdrawal, on the other copy
save(a);
save(b); // overwrites the deposit
console.log(`Queries: ${queries}`);
console.log(`Saved balance: ${rows.get(1).balance}`); // 70, but 120 was expected
