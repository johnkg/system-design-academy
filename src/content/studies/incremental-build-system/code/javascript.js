// A build graph in JavaScript: topological order, a cycle report, critical-path scheduling with a priority queue,
// a content-hash cache with incremental rebuilds, a shared remote cache, and a nondeterministic step.
// All names and numbers are an example, not measurements.

// Targets: [name, seconds to build, direct dependencies, source text].
const TARGETS = [
  ["base", 2, [], "v1"], ["util", 3, ["base"], "v1"], ["proto", 4, ["base"], "v1"], ["net", 5, ["util", "proto"], "v1"],
  ["db", 6, ["util"], "v1"], ["api", 4, ["net", "db"], "v1"], ["ui", 3, ["util"], "v1"], ["app", 2, ["api", "ui"], "v1"], ["tests", 5, ["app"], "v1"],
  ["docs", 5, [], "v1"], ["lint", 9, [], "v1"],
];
const names = TARGETS.map((t) => t[0]).sort();
const dur = Object.fromEntries(TARGETS.map((t) => [t[0], t[1]]));
const deps = Object.fromEntries(TARGETS.map((t) => [t[0], [...t[2]].sort()]));
const dependents = Object.fromEntries(names.map((n) => [n, names.filter((m) => deps[m].includes(n))]));

// A small binary min-heap of [priority, name] pairs: lower priority first, ties broken by name.
class Heap {
  constructor() { this.a = []; }
  less(x, y) { return x[0] !== y[0] ? x[0] < y[0] : x[1] < y[1]; }
  get size() { return this.a.length; }
  push(item) {
    const a = this.a; a.push(item);
    let i = a.length - 1;
    while (i > 0) {
      const p = (i - 1) >> 1;
      if (!this.less(a[i], a[p])) break;
      [a[i], a[p]] = [a[p], a[i]]; i = p;
    }
  }
  pop() {
    const a = this.a, top = a[0], last = a.pop();
    if (a.length > 0) {
      a[0] = last;
      let i = 0;
      for (;;) {
        const l = 2 * i + 1, r = l + 1; let m = i;
        if (l < a.length && this.less(a[l], a[m])) m = l;
        if (r < a.length && this.less(a[r], a[m])) m = r;
        if (m === i) break;
        [a[i], a[m]] = [a[m], a[i]]; i = m;
      }
    }
    return top;
  }
}

// 1. Topological order (Kahn). Ties go to the smaller name so the order is the same on every run.
// Returns the order and the targets that could never be placed (empty when there is no cycle).
function topoOrder(depMap, all) {
  const indeg = Object.fromEntries(all.map((n) => [n, depMap[n].length]));
  const heap = new Heap();
  for (const n of all) if (indeg[n] === 0) heap.push([0, n]);
  const order = [];
  while (heap.size > 0) {
    const [, n] = heap.pop();
    order.push(n);
    for (const m of all) if (depMap[m].includes(n) && --indeg[m] === 0) heap.push([0, m]);
  }
  return [order, all.filter((n) => !order.includes(n))];
}
const [order] = topoOrder(deps, names);
console.log(`build order: ${order.join(" ")}`);

// 2. Cycle detection with a useful error: Kahn leaves the targets on a cycle (and anything behind it) unplaced.
// Every one of them still depends on another unplaced target, so following those edges must repeat a name.
const cyc = { app: ["core"], codec: ["app"], core: ["codec", "log"], log: [] };
const [, stuck] = topoOrder(cyc, Object.keys(cyc).sort());
const path = [];
let cur = stuck[0];
while (!path.includes(cur)) { path.push(cur); cur = cyc[cur].find((d) => stuck.includes(d)); }
console.log(`cycle: ${[...path.slice(path.indexOf(cur)), cur].join(" -> ")}`);

// 3. Scheduling on 2 workers. Priority is the longest chain of work from a target to the end of the build (its critical path),
// so the heap pops the target with the longest remaining chain first. Alphabetical order is shown for comparison.
const rank = {};
for (const n of [...order].reverse()) rank[n] = dur[n] + Math.max(0, ...dependents[n].map((m) => rank[m]));
function schedule(priority, workers) {
  const indeg = Object.fromEntries(names.map((n) => [n, deps[n].length]));
  const ready = new Heap(), running = [], log = [];
  for (const n of names) if (indeg[n] === 0) ready.push([priority(n), n]);
  let now = 0;
  for (;;) {
    while (ready.size > 0 && running.length < workers) {
      const [, n] = ready.pop();
      running.push([now + dur[n], n]); log.push(`${n}@${now}`);
    }
    if (running.length === 0) break;
    now = Math.min(...running.map((r) => r[0]));
    const done = running.filter((r) => r[0] === now).map((r) => r[1]).sort();
    for (const r of running.filter((x) => x[0] === now)) running.splice(running.indexOf(r), 1);
    for (const n of done) for (const m of dependents[n]) if (--indeg[m] === 0) ready.push([priority(m), m]);
  }
  return [now, log];
}
const [spanCp, logCp] = schedule((n) => -rank[n], 2);
const [spanAlpha] = schedule(() => 0, 2);
console.log(`critical path ${Math.max(...Object.values(rank))} s, total work ${Object.values(dur).reduce((a, b) => a + b, 0)} s`);
console.log(`2 workers, longest chain first: ${spanCp} s (${logCp.join(" ")})`);
console.log(`2 workers, alphabetical: ${spanAlpha} s`);

// 4. Content-hash cache. A target's cache key is a hash of its name, its source and the output hashes of its dependencies.
// Only a target whose key is new is built, so a change rebuilds exactly the targets reachable from it through dependents.
function fnv(s) { // FNV-1a, 32 bits
  let h = 2166136261;
  for (let i = 0; i < s.length; i++) { h ^= s.charCodeAt(i); h = Math.imul(h, 16777619) >>> 0; }
  return h >>> 0;
}
const hex = (h) => h.toString(16).padStart(8, "0");
const source = Object.fromEntries(TARGETS.map((t) => [t[0], t[3]]));
function build(cache, src, stamp = {}) { // stamp[name]: a value the step embeds in its output (a timestamp), if it does
  const out = {}, built = [];
  for (const n of order) {
    const key = fnv(`${n}|${src[n]}|${deps[n].map((d) => out[d]).join(",")}`);
    if (!cache.has(key)) { built.push(n); cache.set(key, fnv(`${key}|${stamp[n] ?? ""}`)); }
    out[n] = cache.get(key);
  }
  return [built, out, cache];
}
function reachable(changed) { // changed targets plus everything that depends on them, directly or not
  const seen = new Set(changed), stack = [...changed];
  while (stack.length > 0) for (const m of dependents[stack.pop()]) if (!seen.has(m)) { seen.add(m); stack.push(m); }
  return order.filter((n) => seen.has(n));
}
const remote = new Map();
const [first, outFirst] = build(remote, source);
console.log(`first build: built ${first.length}, util key output ${hex(outFirst.util)}`);
const edited = { ...source, db: "v2" };
const [second] = build(remote, edited);
console.log(`edit db: built ${second.join(" ")} (reachable from db: ${reachable(["db"]).join(" ")})`);
const [third] = build(remote, source);
console.log(`revert db: built ${third.length}`);

// 5. A second machine with an empty local state, sharing the remote cache, builds nothing for inputs already built.
const [otherMachine] = build(remote, source);
console.log(`second machine, same inputs, shared cache: built ${otherMachine.length}`);

// 6. A nondeterministic step. proto embeds a build time. If its cache entry is gone, rebuilding it gives different bytes,
// so every key downstream changes too. A deterministic proto would be rebuilt alone and its dependents would still hit.
function rebuildAfterEviction(stampBefore, stampAfter) {
  const cache = new Map();
  build(cache, source, { proto: stampBefore });
  const baseOut = cache.get(fnv("base|v1|"));
  cache.delete(fnv(`proto|v1|${baseOut}`));
  return build(cache, source, { proto: stampAfter })[0];
}
console.log(`proto output differs, entry evicted: built ${rebuildAfterEviction("t1", "t2").join(" ")}`);
console.log(`proto output identical, entry evicted: built ${rebuildAfterEviction("t1", "t1").join(" ")}`);
