// A tiny contract checker: each consumer lists the fields and types it reads, the provider response is a list of
// [field, type] pairs, extra fields are ignored. Runs six provider changes and compares with a strict schema diff.

const BASE = [["id", "int"], ["name", "string"], ["email", "string"], ["plan", "string"], ["balance", "int"], ["nickname", "string"]];

const CONSUMERS = [
  ["web", [["id", "int"], ["name", "string"], ["email", "string"]]],
  ["mobile", [["id", "int"], ["name", "string"]]],
  ["billing", [["id", "int"], ["plan", "string"], ["balance", "int"]]],
];

const remove = (resp, field) => resp.filter(([f]) => f !== field);
const rename = (resp, field, newName) => resp.map(([f, t]) => [f === field ? newName : f, t]);
const add = (resp, field, typeName) => [...resp, [field, typeName]];
const retype = (resp, field, typeName) => resp.map(([f, t]) => [f, f === field ? typeName : t]);

function check(expected, resp) {
  const actual = new Map(resp);
  const problems = [];
  for (const [field, typeName] of expected) {
    if (!actual.has(field)) problems.push(`${field} missing`);
    else if (actual.get(field) !== typeName) problems.push(`${field} is ${actual.get(field)}, expected ${typeName}`);
  }
  return problems;
}

function strictDiff(resp) {
  const oldMap = new Map(BASE), newMap = new Map(resp);
  let removed = 0, added = 0, changed = 0;
  for (const [f, t] of oldMap) {
    if (!newMap.has(f)) removed++;
    else if (newMap.get(f) !== t) changed++;
  }
  for (const f of newMap.keys()) if (!oldMap.has(f)) added++;
  return removed + added + changed;
}

const SCENARIOS = [
  ["baseline", BASE],
  ["remove email", remove(BASE, "email")],
  ["rename name to full_name", rename(BASE, "name", "full_name")],
  ["add locale", add(BASE, "locale", "string")],
  ["balance becomes string", retype(BASE, "balance", "string")],
  ["remove nickname", remove(BASE, "nickname")],
];

let totalFailures = 0;
let totalFlags = 0;
for (const [label, resp] of SCENARIOS) {
  console.log(`scenario: ${label}`);
  let broken = 0;
  for (const [name, expected] of CONSUMERS) {
    const problems = check(expected, resp);
    if (problems.length > 0) {
      broken++;
      console.log(`  ${name}: FAIL (${problems.join("; ")})`);
    } else {
      console.log(`  ${name}: pass`);
    }
  }
  const verdict = broken === 0 ? "can deploy" : "cannot deploy";
  const flags = strictDiff(resp);
  console.log(`  can-i-deploy: ${verdict} (${broken} of ${CONSUMERS.length} consumers broken)`);
  console.log(`  strict schema diff: ${flags} changes flagged`);
  totalFailures += broken;
  totalFlags += flags;
}

console.log(`total: ${totalFailures} consumer failures, ${totalFlags} strict schema flags`);
