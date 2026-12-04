// Facet counts over columnar field values with filter bitsets, multi-select semantics and a per-shard top-k merge, on a fixed catalog.
const BRAND = ["acme", "acme", "acme", "bolt", "bolt", "bolt", "bolt", "core", "core", "core", "acme", "bolt"];
const COLOR = ["black", "white", "black", "black", "red", "white", "black", "red", "white", "black", "red", "black"];
const COLUMNS = { brand: BRAND, color: COLOR };
const N = BRAND.length;

// A filter is a bitset over document ids. It does not score, so it can be cached and reused.
function filterBits(column, value) {
  return column.map((v) => (v === value ? 1 : 0));
}

function andBits(masks) {
  let bits = new Array(N).fill(1);
  for (const m of masks) bits = bits.map((a, i) => a & m[i]);
  return bits;
}

// Walk the column (doc values) once and count the values of documents whose bit is set.
function countFacet(column, bits, rows = null) {
  const counts = new Map();
  const ids = rows === null ? [...Array(N).keys()] : rows;
  for (const i of ids) {
    if (bits[i]) counts.set(column[i], (counts.get(column[i]) || 0) + 1);
  }
  return counts;
}

function ranked(counts) {
  return [...counts.entries()].sort((a, b) => b[1] - a[1] || (a[0] < b[0] ? -1 : a[0] > b[0] ? 1 : 0));
}

function fmt(counts) {
  return ranked(counts).map(([k, v]) => `${k}=${v}`).join(" ");
}

function run(filters) {
  const names = Object.keys(filters);
  const masks = {};
  for (const f of names) masks[f] = filterBits(COLUMNS[f], filters[f]);
  const hits = andBits(names.map((f) => masks[f]));
  console.log(`filters ${names.map((f) => `${f}=${filters[f]}`).join(" ")} -> ${hits.reduce((a, b) => a + b, 0)} of ${N} match`);
  for (const field of Object.keys(COLUMNS)) {
    const naive = countFacet(COLUMNS[field], hits);
    // Multi-select: leave this facet's own filter out of the bits used to count it.
    const others = andBits(names.filter((f) => f !== field).map((f) => masks[f]));
    const multi = countFacet(COLUMNS[field], others);
    console.log(`  ${field} facet over result: ${fmt(naive)}`);
    console.log(`  ${field} facet multi-select: ${fmt(multi)}`);
  }
}

function mergedTopK(shards, k) {
  const merged = new Map();
  const all = new Array(N).fill(1);
  for (let s = 0; s < shards; s++) {
    const rows = [...Array(N).keys()].filter((i) => i % shards === s);
    for (const [key, c] of ranked(countFacet(BRAND, all, rows)).slice(0, k)) {
      merged.set(key, (merged.get(key) || 0) + c);
    }
  }
  return merged;
}

run({ color: "black" });
run({ color: "black", brand: "bolt" });
console.log(`brand exact: ${fmt(countFacet(BRAND, new Array(N).fill(1)))}`);
for (const k of [1, 2]) console.log(`3 shards, top-${k} per shard: ${fmt(mergedTopK(3, k))}`);
