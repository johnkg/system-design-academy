# Proration in integer cents: credit for the unused old plan, charge for the new plan, net line, and a dunning schedule.
CYCLE_DAYS = 30
SECONDS_PER_DAY = 86400


def fmt(cents):
    sign = "-" if cents < 0 else ""
    a = abs(cents)
    return f"{sign}{a // 100}.{a % 100:02d}"


def prorate(price, remaining, total):
    # price * remaining / total rounded half up, multiply first and divide last
    return (price * remaining * 2 + total) // (total * 2)


def change_plan(old_price, new_price, elapsed_seconds):
    total = CYCLE_DAYS * SECONDS_PER_DAY
    remaining = total - elapsed_seconds
    credit = prorate(old_price, remaining, total)
    charge = prorate(new_price, remaining, total)
    return credit, charge, charge - credit


def show(label, old_price, new_price, day, hour=0):
    credit, charge, net = change_plan(old_price, new_price, day * SECONDS_PER_DAY + hour * 3600)
    print(f"{label}: credit {fmt(credit)}, charge {fmt(charge)}, net {fmt(net)}")
    return net


up = show("upgrade 30.00 to 60.00 on day 10", 3000, 6000, 10)
show("same change at noon on day 10", 3000, 6000, 10, 12)
show("upgrade 29.99 to 59.99 on day 11", 2999, 5999, 11)
down = show("downgrade 60.00 to 30.00 on day 10", 6000, 3000, 10)
print(f"next invoice after upgrade: renewal {fmt(6000)} + proration {fmt(up)} = {fmt(6000 + up)}")
print(f"next invoice after downgrade: renewal {fmt(3000)} + proration {fmt(down)} = {fmt(3000 + down)}")

# Dunning: the renewal failed on day 30, retry after these offsets in days (illustrative schedule).
offsets = [1, 3, 5, 7]
print("retry days: " + ", ".join(str(30 + o) for o in offsets))
