// Lazy Initialization in JavaScript. The race demo is single-threaded: a tiny scheduler replays a fixed
// order of steps, so the interleaving is the same on every run. JavaScript itself runs one thread at a time, but the same race appears across await points (cache the promise, not the result).
// In languages with real threads, use a lock or a safe lazy type.

class Lazy {
  #name;
  #cost;
  #value = null;
  builds = 0;
  paid = 0;

  constructor(name, cost) { this.#name = name; this.#cost = cost; }

  // Check and build are one step here, which is what a lock (or a lazy type) gives you
  get() {
    if (this.#value !== null) {
      console.log(`${this.#name}: cached`);
      return this.#value;
    }
    console.log(`${this.#name}: build (cost ${this.#cost})`);
    this.builds++;
    this.paid += this.#cost;
    this.#value = { name: this.#name };
    return this.#value;
  }

  // The unsafe halves, used only by the scheduler below
  isEmpty() { return this.#value === null; }
  buildNow(who) {
    console.log(`${who} builds ${this.#name} (cost ${this.#cost})`);
    this.builds++;
    this.paid += this.#cost;
    this.#value = { name: this.#name }; // Overwrites an instance another thread may already hold
  }
}

console.log("-- lazy: first use builds, later uses reuse");
const services = [new Lazy("search index", 50), new Lazy("report engine", 80), new Lazy("pdf renderer", 120)];
console.log("startup: nothing built, cost paid 0");
services[0].get();
services[0].get();
const paid = services.reduce((sum, s) => sum + s.paid, 0);
console.log(`cost paid ${paid}, cost avoided ${80 + 120} (report engine and pdf renderer never used)`);

console.log("-- race: naive check then build, fixed interleaving");
const naive = new Lazy("report engine", 80);
const sawEmpty = {};
const schedule = [["A", "check"], ["B", "check"], ["A", "build"], ["B", "build"]];
for (const [who, step] of schedule) {
  if (step === "check") {
    sawEmpty[who] = naive.isEmpty();
    console.log(`${who} checks: ${sawEmpty[who] ? "empty" : "cached"}`);
  } else if (sawEmpty[who]) {
    naive.buildNow(who);
  }
}
console.log(`builds ${naive.builds}, cost paid ${naive.paid}, and the first instance is overwritten`);

console.log("-- fixed: check and build as one step, like holding a lock");
const safe = new Lazy("report engine", 80);
for (const who of ["A", "B"]) {
  process.stdout.write(`${who} gets `);
  safe.get();
}
console.log(`builds ${safe.builds}, cost paid ${safe.paid}`);
