// Serverless toy model with fixed toy prices (not any provider's real prices). No randomness.
const PER_MILLION = 0.2;       // dollars per million invocations
const PER_GB_SECOND = 0.00002; // dollars per GB-second
const MEMORY_GB = 0.5;
const DURATION = 0.1;          // seconds per invocation
const MONTH_SECONDS = 2592000; // 30 days
const SERVER_PRICE = 50;       // dollars per month per always-on server
const SERVER_RPS = 60;         // usable requests per second per server
const MIN_SERVERS = 2;         // redundancy floor
const f3 = (x) => x.toFixed(3);

const perRequest = PER_MILLION / 1000000 + MEMORY_GB * DURATION * PER_GB_SECOND;
const functionCost = (rps) => rps * MONTH_SECONDS * perRequest;
const servers = (rps) => Math.max(MIN_SERVERS, Math.ceil(rps / SERVER_RPS));

// 1. Monthly cost: functions vs an always-on fleet.
for (const rps of [1, 10, 30, 100, 300, 1000]) {
  const fn = functionCost(rps);
  const fleet = servers(rps) * SERVER_PRICE;
  console.log(`rps ${rps}: functions ${f3(fn)}, fleet ${f3(fleet)} (${servers(rps)} servers), cheaper: ${fn < fleet ? 'functions' : 'fleet'}`);
}
console.log(`crossover against the 2-server floor: ${f3((MIN_SERVERS * SERVER_PRICE) / (MONTH_SECONDS * perRequest))} rps`);

// 2. Cold starts: one instance, kept warm for 600 s after its last request, Poisson arrivals.
const KEEP_WARM = 600, WARM = 0.1, COLD_EXTRA = 0.8;
for (const rps of [0.001, 0.002, 0.005, 0.008, 0.1]) {
  const share = Math.exp(-rps * KEEP_WARM);
  const p99 = share > 0.01 ? WARM + COLD_EXTRA : WARM;
  console.log(`rps ${rps}: cold share ${f3(share)}, p99 ${f3(p99)} s, mean ${f3(WARM + COLD_EXTRA * share)} s`);
}

// 3. Concurrency and database connections: one connection per running function vs a shared pool of 20.
const DB_LIMIT = 80, POOL = 20;
for (const rps of [100, 300, 1000, 2000]) {
  const running = Math.ceil(rps * DURATION);
  console.log(`rps ${rps}: ${running} running, direct ${running <= DB_LIMIT ? 'ok' : 'refused'} (${running} of ${DB_LIMIT}), pooled uses ${Math.min(running, POOL)} of ${DB_LIMIT}`);
}

// 4. At-least-once delivery: a duplicate message charges twice unless the handler is idempotent.
const deliveries = [['a', 10], ['b', 20], ['b', 20], ['c', 30]];
let naive = 0, safe = 0;
const seen = new Set();
for (const [id, amount] of deliveries) {
  naive += amount;
  if (!seen.has(id)) { seen.add(id); safe += amount; }
}
console.log(`deliveries ${deliveries.length}: naive total ${naive}, idempotent total ${safe}`);
