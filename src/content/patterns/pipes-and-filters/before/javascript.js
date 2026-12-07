// Without the pattern: one function does every step, and the audit job gets its own copy.
const lines = ["  ERROR Disk full ", "", "# rotated at midnight", "info started", "ERROR disk full", "   ", "Info Started"];

function cleanForAnalysis(input) {
  const seen = new Set();
  const out = [];
  for (const raw of input) {
    const line = raw.trim();
    if (line === "") continue;
    const lower = line.toLowerCase();
    if (seen.has(lower)) continue;
    seen.add(lower);
    out.push(lower);
  }
  return out;
}

// Copy of the function above, with the dedupe step cut out. The two copies will drift apart.
function cleanForAudit(input) {
  const out = [];
  for (const raw of input) {
    const line = raw.trim();
    if (line === "") continue;
    out.push(line.toLowerCase());
  }
  return out;
}

console.log(`analysis: ${JSON.stringify(cleanForAnalysis(lines))}`);
console.log(`audit: ${JSON.stringify(cleanForAudit(lines))}`);
