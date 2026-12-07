// Without the pattern: every expensive service is built at startup, used or not.

const services = [
  { name: "search index", cost: 50 },
  { name: "report engine", cost: 80 },
  { name: "pdf renderer", cost: 120 },
];

let paid = 0;
for (const s of services) {
  console.log(`startup: build ${s.name} (cost ${s.cost})`);
  paid += s.cost;
}
console.log(`startup cost paid: ${paid}`);
console.log("request: uses search index");
console.log(`cost of things never used: ${paid - services[0].cost}`);
