// Build vs buy with fixed toy numbers (one currency unit, volume in thousands of requests), no randomness.
const MONTHS = 60;
const BUILD_UPFRONT = 150000, BUILD_FIXED = 6000, BUILD_UNIT = 1; // build: big upfront, flat run cost, small cost per unit
const BUY_SETUP = 10000, BUY_UNIT = 5; // buy: small setup, price per unit of volume

// Volume in month m is growth * m, so it rises by the same step every month.
const cumulative = (growth) => {
  const build = [], buy = [];
  let b = BUILD_UPFRONT, s = BUY_SETUP;
  for (let m = 1; m <= MONTHS; m++) {
    const volume = growth * m;
    b += BUILD_FIXED + BUILD_UNIT * volume;
    s += BUY_UNIT * volume;
    build.push(b);
    buy.push(s);
  }
  return { build, buy };
};

// 1. Crossover month: first month where cumulative buy cost is above cumulative build cost.
for (const growth of [50, 100, 200]) {
  const { build, buy } = cumulative(growth);
  let cross = 0;
  for (let m = 1; m <= MONTHS; m++) if (buy[m - 1] > build[m - 1]) { cross = m; break; }
  const where = cross > 0 ? `crossover month ${cross}` : `no crossover within ${MONTHS} months`;
  console.log(`growth ${growth} a month: ${where}; month ${MONTHS} build ${build[MONTHS - 1]}, buy ${buy[MONTHS - 1]}`);
}

// 2. Cumulative cost over time at growth 100.
const { build, buy } = cumulative(100);
for (const m of [12, 24, 36, 48, 60]) console.log(`month ${m}: build ${build[m - 1]}, buy ${buy[m - 1]}`);

// 3. Switching cost to another vendor, with and without a portability layer (5 vendor-specific features used).
const DATA = 40000, PER_SITE = 500, ADAPTER = 8000, PER_FEATURE = 4000, SKILLS = 10000, PARALLEL = 20000;
const LAYER_BUILD = 15000, LAYER_MAINTENANCE = 300, FEATURES = 5;
const layerCost = LAYER_BUILD + LAYER_MAINTENANCE * MONTHS;
for (const sites of [60, 200]) {
  const common = DATA + FEATURES * PER_FEATURE + SKILLS + PARALLEL;
  const without = common + sites * PER_SITE;
  const withLayer = common + ADAPTER;
  const saving = without - withLayer;
  const breakEven = layerCost / saving;
  const verdict = breakEven > 1 ? 'never pays' : 'pays if a switch is more likely than that';
  console.log(`call sites ${sites}: switch without layer ${without}, with layer ${withLayer}, saving ${saving}, layer costs ${layerCost}, break-even switch probability ${breakEven.toFixed(3)} (${verdict})`);
}
