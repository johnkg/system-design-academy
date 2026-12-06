// Proration in integer cents: credit for the unused old plan, charge for the new plan, net line, and a dunning schedule.
using System;
using System.Linq;

public static class Program
{
    private const long CycleDays = 30;
    private const long SecondsPerDay = 86400;

    private static string Fmt(long cents)
    {
        var sign = cents < 0 ? "-" : "";
        var a = Math.Abs(cents);
        return $"{sign}{a / 100}.{(a % 100).ToString("00")}";
    }

    // price * remaining / total rounded half up, multiply first and divide last
    private static long Prorate(long price, long remaining, long total) => (price * remaining * 2 + total) / (total * 2);

    private static long Show(string label, long oldPrice, long newPrice, long day, long hour = 0)
    {
        var total = CycleDays * SecondsPerDay;
        var remaining = total - (day * SecondsPerDay + hour * 3600);
        var credit = Prorate(oldPrice, remaining, total);
        var charge = Prorate(newPrice, remaining, total);
        var net = charge - credit;
        Console.WriteLine($"{label}: credit {Fmt(credit)}, charge {Fmt(charge)}, net {Fmt(net)}");
        return net;
    }

    public static void Main()
    {
        var up = Show("upgrade 30.00 to 60.00 on day 10", 3000, 6000, 10);
        Show("same change at noon on day 10", 3000, 6000, 10, 12);
        Show("upgrade 29.99 to 59.99 on day 11", 2999, 5999, 11);
        var down = Show("downgrade 60.00 to 30.00 on day 10", 6000, 3000, 10);
        Console.WriteLine($"next invoice after upgrade: renewal {Fmt(6000)} + proration {Fmt(up)} = {Fmt(6000 + up)}");
        Console.WriteLine($"next invoice after downgrade: renewal {Fmt(3000)} + proration {Fmt(down)} = {Fmt(3000 + down)}");

        // Dunning: the renewal failed on day 30, retry after these offsets in days (illustrative schedule).
        int[] offsets = { 1, 3, 5, 7 };
        Console.WriteLine("retry days: " + string.Join(", ", offsets.Select(o => 30 + o)));
    }
}
