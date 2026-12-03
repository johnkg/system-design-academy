// Page cost for three routing designs, a total cross-check, duplicate detection and an auto-accept threshold, in JavaScript.
// The prices and rates are an example, not measurements. Money is in whole units (micro-dollars, cents) to keep the output exact.
const NATIVE = 20, OCR = 1500, LAYOUT = 400, LLM = 4500; // micro-dollars per page

function fnv1a(text) {
  // a small stand-in for the content hash; real intake uses a cryptographic hash of the file bytes
  let h = 2166136261;
  for (const b of new TextEncoder().encode(text)) {
    h = Math.imul(h ^ b, 16777619) >>> 0;
  }
  return h;
}

const uploads = ["inv-1001 acme 249.99", "inv-1002 globex 80.00", "inv-1001 acme 249.99",
  "contract-77 initech", "inv-1002 globex 80.00", "inv-1003 acme 15.50"];
const seen = new Set();
let unique = 0;
for (const u of uploads) {
  const h = fnv1a(u);
  if (!seen.has(h)) {
    seen.add(h);
    unique += 1;
  }
}
console.log(`uploads ${uploads.length}, unique ${unique}, duplicates skipped ${uploads.length - unique}`);

function perPage(scanned, ocrNative, llmPercent) {
  const text = scanned || ocrNative ? OCR : NATIVE;
  return text + LAYOUT + Math.floor((LLM * llmPercent) / 100);
}

function centsPer1000(scannedPercent, ocrNative, llmPercent) {
  const blended = Math.floor((scannedPercent * perPage(true, ocrNative, llmPercent)
    + (100 - scannedPercent) * perPage(false, ocrNative, llmPercent)) / 100);
  return Math.floor(blended / 10); // micro-dollars per page to cents per 1000 pages
}

const dollars = (cents) => `$${Math.floor(cents / 100)}.${String(cents % 100).padStart(2, "0")}`;

console.log(`OCR every page, model on every page: ${dollars(centsPer1000(40, true, 100))} per 1000 pages`);
console.log(`native text when present: ${dollars(centsPer1000(40, false, 100))} per 1000 pages`);
console.log(`native text, model only on 50% of pages: ${dollars(centsPer1000(40, false, 50))} per 1000 pages`);

function checkTotal(name, lines, tax, stated) {
  const sum = lines.reduce((a, b) => a + b, 0);
  const expected = sum + tax;
  const diff = Math.abs(stated - expected);
  const status = diff <= 1 ? "ok" : "send to review";
  console.log(`${name}: lines ${sum} + tax ${tax} = ${expected}, stated ${stated}, difference ${diff} cents, ${status}`);
}

checkTotal("invoice A", [12500, 4999, 7500], 2000, 26999);
checkTotal("invoice B", [12500, 4999, 7500], 2000, 26899);

// Confidence buckets per 10,000 fields: share, wrong fields per 1000 in the bucket, and the lowest score in the bucket.
const SHARE = [7000, 1800, 700, 300, 160, 40];
const ERR = [1, 5, 20, 80, 250, 500];
const LOWER = [99, 95, 90, 80, 60, 0];

function at(threshold, errFactor) {
  let accepted = 0, review = 0, wrong = 0;
  for (let i = 0; i < SHARE.length; i++) {
    if (LOWER[i] >= threshold) {
      accepted += SHARE[i];
      wrong += Math.floor((SHARE[i] * ERR[i] * errFactor) / 1000);
    } else {
      review += SHARE[i];
    }
  }
  return [accepted * 10, review * 10, wrong * 10]; // per 100,000 fields
}

for (const t of [99, 95, 90]) {
  const [a, r, w] = at(t, 1);
  console.log(`threshold ${t}: auto-accepted ${a}, to review ${r}, wrong shipped ${w}`);
}
{
  const [a, r, w] = at(95, 2);
  console.log(`threshold 95, overconfident scores: auto-accepted ${a}, to review ${r}, wrong shipped ${w}`);
}
