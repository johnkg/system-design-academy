// Sticky vs stateless routing: toy model with made-up numbers. No randomness.
// 4 instances, 16 users. Sticky: a user is pinned to one instance that holds the session in memory.
// Stateless: the session lives in a shared store and each request goes to the next instance in turn.
const INSTANCES = 4, USERS = 16, HEAVY_WEIGHT = 10, IN_FLIGHT = 2;
const APP_MS = 5, STORE_HOP_MS = 1;
const f3 = (x) => x.toFixed(3);
const home = (u) => (u * 3 + Math.floor(u / 3) * 2) % INSTANCES; // the pinned instance of user u

// Run one scenario. event: none | crash0 | scalein | scalein-drain | storedown. heavy = number of heavy users (ids 0..heavy-1).
function run(mode, event, heavy) {
  const weight = (u) => (u < heavy ? HEAVY_WEIGHT : 1);
  let total = 0;
  for (let u = 0; u < USERS; u++) total += weight(u);
  const removed = event === 'crash0' ? 0 : event.startsWith('scalein') ? INSTANCES - 1 : -1;
  const live = [];
  for (let i = 0; i < INSTANCES; i++) if (i !== removed) live.push(i);
  const load = new Array(INSTANCES).fill(0);
  let lost = 0;
  for (let u = 0; u < USERS; u++) {
    let target = home(u);
    if (target === removed) {
      if (mode === 'sticky') lost += 1; // the session lived only in that instance's memory
      while (!live.includes(target)) target = (target + 1) % INSTANCES; // next live instance
    }
    if (mode === 'sticky') load[target] += weight(u);
  }
  if (mode === 'stateless') for (const i of live) load[i] = total / live.length;
  const shown = live.map((i) => load[i]);
  const mean = total / live.length;
  const shutdownFail = event === 'crash0' || event === 'scalein' ? IN_FLIGHT : 0;
  const outageFail = event === 'storedown' && mode === 'stateless' ? total : 0;
  const ms = APP_MS + (mode === 'stateless' ? STORE_HOP_MS : 0);
  console.log(`${mode} ${event} heavy ${heavy}: live ${live.length}, sessions lost ${lost}, requests failed ${shutdownFail + outageFail}, load [${shown.map(f3).join(', ')}], skew ${f3(Math.max(...shown) / mean)}, latency ${ms} ms`);
}

for (const mode of ['sticky', 'stateless']) {
  for (const heavy of [0, 4]) run(mode, 'none', heavy);
  for (const event of ['crash0', 'scalein', 'scalein-drain', 'storedown']) run(mode, event, 4);
}
