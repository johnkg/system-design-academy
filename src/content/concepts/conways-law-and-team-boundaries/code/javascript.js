// Conway's law toy model: cross-team hand-offs for three features under two team layouts,
// and communication paths n(n-1)/2. Toy numbers, no randomness.
const features = [
  { name: 'promo code', edges: [['cart-ui', 'cart-svc'], ['cart-svc', 'cart-data']] },
  { name: 'regional prices', edges: [['cat-ui', 'cat-svc'], ['cat-svc', 'cat-data'], ['cat-svc', 'cart-svc']] },
  { name: 'card checkout', edges: [['cart-ui', 'cart-svc'], ['cart-svc', 'pay-svc'], ['pay-svc', 'pay-data']] },
];
const layouts = {
  layer: (c) => c.endsWith('-ui') ? 'ui team' : c.endsWith('-svc') ? 'service team' : 'data team',
  domain: (c) => c.split('-')[0] + ' team',
};

for (const [layout, owner] of Object.entries(layouts)) {
  let total = 0;
  for (const f of features) {
    const handoffs = f.edges.filter(([a, b]) => owner(a) !== owner(b)).length;
    const teams = new Set(f.edges.flat().map(owner)).size;
    total += handoffs;
    console.log(`layout ${layout}: ${f.name}: ${handoffs} hand-offs, ${teams} teams`);
  }
  console.log(`layout ${layout}: total ${total} hand-offs`);
}

const paths = (n) => (n * (n - 1)) / 2;
for (const n of [5, 8, 12, 20, 60]) console.log(`people ${n}: ${paths(n)} paths`);

// Split 20 people into t equal teams: paths inside each team plus one path per pair of teams.
for (const t of [1, 2, 4]) {
  const size = 20 / t;
  console.log(`20 people in ${t} teams of ${size}: ${t * paths(size)} inside, ${paths(t)} between, ${t * paths(size) + paths(t)} total`);
}
