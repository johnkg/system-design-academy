# Build vs buy with fixed toy numbers (one currency unit, volume in thousands of requests), no randomness.
MONTHS = 60
BUILD_UPFRONT, BUILD_FIXED, BUILD_UNIT = 150000, 6000, 1  # build: big upfront, flat run cost, small cost per unit
BUY_SETUP, BUY_UNIT = 10000, 5  # buy: small setup, price per unit of volume


# Volume in month m is growth * m, so it rises by the same step every month.
def cumulative(growth):
    build, buy = [], []
    b, s = BUILD_UPFRONT, BUY_SETUP
    for m in range(1, MONTHS + 1):
        volume = growth * m
        b += BUILD_FIXED + BUILD_UNIT * volume
        s += BUY_UNIT * volume
        build.append(b)
        buy.append(s)
    return build, buy


# 1. Crossover month: first month where cumulative buy cost is above cumulative build cost.
for growth in (50, 100, 200):
    build, buy = cumulative(growth)
    cross = 0
    for m in range(1, MONTHS + 1):
        if buy[m - 1] > build[m - 1]:
            cross = m
            break
    where = f"crossover month {cross}" if cross > 0 else f"no crossover within {MONTHS} months"
    print(f"growth {growth} a month: {where}; month {MONTHS} build {build[MONTHS - 1]}, buy {buy[MONTHS - 1]}")

# 2. Cumulative cost over time at growth 100.
build, buy = cumulative(100)
for m in (12, 24, 36, 48, 60):
    print(f"month {m}: build {build[m - 1]}, buy {buy[m - 1]}")

# 3. Switching cost to another vendor, with and without a portability layer (5 vendor-specific features used).
DATA, PER_SITE, ADAPTER, PER_FEATURE, SKILLS, PARALLEL = 40000, 500, 8000, 4000, 10000, 20000
LAYER_BUILD, LAYER_MAINTENANCE, FEATURES = 15000, 300, 5
layer_cost = LAYER_BUILD + LAYER_MAINTENANCE * MONTHS
for sites in (60, 200):
    common = DATA + FEATURES * PER_FEATURE + SKILLS + PARALLEL
    without = common + sites * PER_SITE
    with_layer = common + ADAPTER
    saving = without - with_layer
    break_even = layer_cost / saving
    verdict = "never pays" if break_even > 1 else "pays if a switch is more likely than that"
    print(f"call sites {sites}: switch without layer {without}, with layer {with_layer}, saving {saving}, layer costs {layer_cost}, break-even switch probability {break_even:.3f} ({verdict})")
