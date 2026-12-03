// Page cost for three routing designs, a total cross-check, duplicate detection and an auto-accept threshold, in C#.
// The prices and rates are an example, not measurements. Money is in whole units (micro-dollars, cents) to keep the output exact.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

public static class Program
{
    private const int Native = 20, Ocr = 1500, Layout = 400, Llm = 4500; // micro-dollars per page

    // a small stand-in for the content hash; real intake uses a cryptographic hash of the file bytes
    private static uint Fnv1a(string text)
    {
        uint h = 2166136261;
        foreach (var b in Encoding.UTF8.GetBytes(text))
        {
            h ^= b;
            h *= 16777619;
        }
        return h;
    }

    private static int PerPage(bool scanned, bool ocrNative, int llmPercent)
    {
        var text = scanned || ocrNative ? Ocr : Native;
        return text + Layout + Llm * llmPercent / 100;
    }

    private static int CentsPer1000(int scannedPercent, bool ocrNative, int llmPercent)
    {
        var blended = (scannedPercent * PerPage(true, ocrNative, llmPercent)
            + (100 - scannedPercent) * PerPage(false, ocrNative, llmPercent)) / 100;
        return blended / 10; // micro-dollars per page to cents per 1000 pages
    }

    private static string Dollars(int cents) => $"${cents / 100}.{cents % 100:D2}";

    private static void CheckTotal(string name, int[] lines, int tax, int stated)
    {
        var sum = lines.Sum();
        var expected = sum + tax;
        var diff = Math.Abs(stated - expected);
        var status = diff <= 1 ? "ok" : "send to review";
        Console.WriteLine($"{name}: lines {sum} + tax {tax} = {expected}, stated {stated}, difference {diff} cents, {status}");
    }

    // Confidence buckets per 10,000 fields: share, wrong fields per 1000 in the bucket, and the lowest score in the bucket.
    private static readonly int[] Share = { 7000, 1800, 700, 300, 160, 40 };
    private static readonly int[] Err = { 1, 5, 20, 80, 250, 500 };
    private static readonly int[] Lower = { 99, 95, 90, 80, 60, 0 };

    private static (int, int, int) At(int threshold, int errFactor)
    {
        int accepted = 0, review = 0, wrong = 0;
        for (var i = 0; i < Share.Length; i++)
        {
            if (Lower[i] >= threshold)
            {
                accepted += Share[i];
                wrong += Share[i] * Err[i] * errFactor / 1000;
            }
            else
            {
                review += Share[i];
            }
        }
        return (accepted * 10, review * 10, wrong * 10); // per 100,000 fields
    }

    public static void Main()
    {
        var uploads = new[] { "inv-1001 acme 249.99", "inv-1002 globex 80.00", "inv-1001 acme 249.99",
            "contract-77 initech", "inv-1002 globex 80.00", "inv-1003 acme 15.50" };
        var seen = new HashSet<uint>();
        var unique = 0;
        foreach (var u in uploads)
        {
            if (seen.Add(Fnv1a(u))) unique++;
        }
        Console.WriteLine($"uploads {uploads.Length}, unique {unique}, duplicates skipped {uploads.Length - unique}");

        Console.WriteLine($"OCR every page, model on every page: {Dollars(CentsPer1000(40, true, 100))} per 1000 pages");
        Console.WriteLine($"native text when present: {Dollars(CentsPer1000(40, false, 100))} per 1000 pages");
        Console.WriteLine($"native text, model only on 50% of pages: {Dollars(CentsPer1000(40, false, 50))} per 1000 pages");

        CheckTotal("invoice A", new[] { 12500, 4999, 7500 }, 2000, 26999);
        CheckTotal("invoice B", new[] { 12500, 4999, 7500 }, 2000, 26899);

        foreach (var t in new[] { 99, 95, 90 })
        {
            var (a, r, w) = At(t, 1);
            Console.WriteLine($"threshold {t}: auto-accepted {a}, to review {r}, wrong shipped {w}");
        }
        var (a2, r2, w2) = At(95, 2);
        Console.WriteLine($"threshold 95, overconfident scores: auto-accepted {a2}, to review {r2}, wrong shipped {w2}");
    }
}
