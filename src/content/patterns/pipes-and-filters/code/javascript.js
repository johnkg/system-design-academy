// Pipes and Filters in JavaScript. Each filter takes an array of lines and returns an array (batch style).
// Generator functions (function*) would stream one item at a time instead, but a filter like dedupe needs state and a sort needs all input.

const trim = { name: "trim", apply: (items) => items.map((s) => s.trim()) };
const dropBlank = { name: "dropBlank", apply: (items) => items.filter((s) => s !== "") };
const lowercase = { name: "lowercase", apply: (items) => items.map((s) => s.toLowerCase()) };
const dedupe = { name: "dedupe", apply: (items) => [...new Set(items)] }; // Keeps a set of seen lines: needs state, but could still stream

class Pipeline {
  #filters = [];

  add(filter) {
    this.#filters.push(filter);
    return this; // Allows chaining: new Pipeline().add(a).add(b)
  }

  run(label, items) {
    let current = items;
    for (const f of this.#filters) {
      current = f.apply(current); // The output of one filter is the input of the next
      console.log(`[${label}] ${f.name} -> ${current.length} lines`);
    }
    return current;
  }
}

const lines = ["  ERROR Disk full ", "", "# rotated at midnight", "info started", "ERROR disk full", "   ", "Info Started"];

const analysis = new Pipeline().add(trim).add(dropBlank).add(lowercase).add(dedupe);
const audit = new Pipeline().add(trim).add(dropBlank).add(lowercase); // Same filters, no dedupe

console.log(`analysis: ${JSON.stringify(analysis.run("analysis", lines))}`);
console.log(`audit: ${JSON.stringify(audit.run("audit", lines))}`);
