// Multi-tenancy: ten tenants with skewed load under three isolation models. All numbers are toy numbers.
// Load is requests per second. Capacity is provisioned at 1.6x the load it serves (rounded up).
// Silo: one stack per tenant (minimum capacity 5). Pool: one shared stack. Bridge: the biggest tenant in a silo, the rest pooled.
// Cost = capacity + 20 per stack (toy units). Latency = 50 ms / (1 - utilisation), a queueing-style toy curve.
const LOADS = [60, 10, 10, 5, 5, 4, 3, 1, 1, 1];
const STACK_COST = 20;
const cap = (load) => Math.ceil((load * 16) / 10);
const sum = (xs) => xs.reduce((a, b) => a + b, 0);

function groupsFor(model) {
  const all = LOADS.map((_, i) => i);
  if (model === 'silo') return all.map((i) => ({ members: [i], cap: Math.max(5, cap(LOADS[i])) }));
  if (model === 'pool') return [{ members: all, cap: cap(sum(LOADS)) }];
  return [{ members: [0], cap: cap(LOADS[0]) }, { members: all.slice(1), cap: cap(sum(LOADS.slice(1))) }];
}

function latency(load, capacity) {
  const u = load / capacity;
  return u >= 1 ? Infinity : 50 / (1 - u);
}
const fmt = (ms) => (ms === Infinity ? 'overloaded' : `${ms.toFixed(1)} ms`);

// noisy tenant offers mult times its load; with a quota it is admitted at most 1.5x its normal load
function simulate(model, noisy, mult, quota) {
  const groups = groupsFor(model);
  const admitted = LOADS.map((l, i) => {
    const offered = i === noisy ? l * mult : l;
    return quota ? Math.min(offered, l * 1.5) : offered;
  });
  const rejected = LOADS[noisy] * mult - admitted[noisy];
  const lat = groups.map((g) => latency(sum(g.members.map((i) => admitted[i])), g.cap));
  const groupOf = (i) => groups.findIndex((g) => g.members.includes(i));
  const others = [];
  LOADS.forEach((_, i) => { if (i !== noisy) others.push(lat[groupOf(i)]); });
  const worst = Math.max(...others);
  return { cost: sum(groups.map((g) => g.cap)) + STACK_COST * groups.length, stacks: groups.length, worst, own: lat[groupOf(noisy)], rejected };
}

// Rows per tenant in the shared tables: 10 per unit of load. A query that forgets the tenant filter returns
// every row in the database it runs against: only that tenant's rows in a silo, the whole pool otherwise.
function listInvoices(model, caller, filtered) {
  const rows = LOADS.map((l) => l * 10);
  const groups = groupsFor(model);
  const g = groups.find((x) => x.members.includes(caller));
  const visible = filtered ? [caller] : g.members;
  const returned = sum(visible.map((i) => rows[i]));
  return { returned, foreign: returned - rows[caller] };
}

for (const model of ['silo', 'pool', 'bridge']) {
  const s = simulate(model, 0, 1, false);
  console.log(`${model}: cost ${s.cost}, stacks ${s.stacks}, cost per tenant ${(s.cost / LOADS.length).toFixed(1)}`);
}
const cases = [['T2 x5', 1, 5], ['T1 x2', 0, 2]];
for (const [label, noisy, mult] of cases) {
  for (const quota of [false, true]) {
    for (const model of ['silo', 'pool', 'bridge']) {
      const s = simulate(model, noisy, mult, quota);
      console.log(`${label} quota ${quota ? 'on' : 'off'} ${model}: others worst ${fmt(s.worst)}, noisy own ${fmt(s.own)}, rejected ${s.rejected}`);
    }
  }
}
for (const model of ['silo', 'pool', 'bridge']) {
  const miss = listInvoices(model, 9, false);
  const ok = listInvoices(model, 9, true);
  console.log(`${model}: T10 without tenant filter gets ${miss.returned} rows, ${miss.foreign} belong to others; with filter ${ok.returned} rows, ${ok.foreign} foreign`);
}
