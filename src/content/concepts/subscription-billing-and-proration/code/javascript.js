// Proration in integer cents: credit for the unused old plan, charge for the new plan, net line, and a dunning schedule.
const CYCLE_DAYS = 30;
const SECONDS_PER_DAY = 86400;

function fmt(cents) {
  const sign = cents < 0 ? "-" : "";
  const a = Math.abs(cents);
  return `${sign}${Math.floor(a / 100)}.${String(a % 100).padStart(2, "0")}`;
}

function prorate(price, remaining, total) {
  // price * remaining / total rounded half up, multiply first and divide last
  return Math.floor((price * remaining * 2 + total) / (total * 2));
}

function changePlan(oldPrice, newPrice, elapsedSeconds) {
  const total = CYCLE_DAYS * SECONDS_PER_DAY;
  const remaining = total - elapsedSeconds;
  const credit = prorate(oldPrice, remaining, total);
  const charge = prorate(newPrice, remaining, total);
  return [credit, charge, charge - credit];
}

function show(label, oldPrice, newPrice, day, hour = 0) {
  const [credit, charge, net] = changePlan(oldPrice, newPrice, day * SECONDS_PER_DAY + hour * 3600);
  console.log(`${label}: credit ${fmt(credit)}, charge ${fmt(charge)}, net ${fmt(net)}`);
  return net;
}

const up = show("upgrade 30.00 to 60.00 on day 10", 3000, 6000, 10);
show("same change at noon on day 10", 3000, 6000, 10, 12);
show("upgrade 29.99 to 59.99 on day 11", 2999, 5999, 11);
const down = show("downgrade 60.00 to 30.00 on day 10", 6000, 3000, 10);
console.log(`next invoice after upgrade: renewal ${fmt(6000)} + proration ${fmt(up)} = ${fmt(6000 + up)}`);
console.log(`next invoice after downgrade: renewal ${fmt(3000)} + proration ${fmt(down)} = ${fmt(3000 + down)}`);

// Dunning: the renewal failed on day 30, retry after these offsets in days (illustrative schedule).
const offsets = [1, 3, 5, 7];
console.log("retry days: " + offsets.map((o) => 30 + o).join(", "));
