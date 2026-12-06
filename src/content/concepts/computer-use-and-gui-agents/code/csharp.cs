// A GUI agent on fixed toy numbers: clicking by coordinates, and what an observation costs per step.
using System;
using System.Globalization;
using System.Linq;

public static class Program
{
    // Screen elements as boxes: name, left, top, width, height (pixels).
    private static readonly (string Name, int Left, int Top, int Width, int Height)[] Elements =
    {
        ("Search box", 100, 20, 300, 30),
        ("Search button", 410, 20, 80, 30),
        ("Cancel button", 495, 20, 80, 30),
    };

    private const double PricePerMillion = 3; // dollars per million input tokens (toy)
    private const double ActionSeconds = 0.5; // running the click or keypress (toy)

    private static string F(double x, int digits) => x.ToString("F" + digits, CultureInfo.InvariantCulture);

    // Pixel grounding: the model predicts a point, and the click lands on whatever is under it.
    private static string Hit(int x, int y)
    {
        foreach (var e in Elements)
        {
            if (x >= e.Left && x < e.Left + e.Width && y >= e.Top && y < e.Top + e.Height) return e.Name;
        }
        return "nothing";
    }

    // Tree grounding: the model names an element, and the program looks it up in the tree.
    private static (string Name, int Left, int Top, int Width, int Height) ByName(string name) => Elements.First(e => e.Name == name);

    private static double ModelSeconds(int tokens) => 1 + tokens / 2000.0; // fixed delay plus reading time (toy)

    public static void Main()
    {
        var target = ByName("Search button");
        var centerX = target.Left + target.Width / 2; // 450
        var centerY = target.Top + target.Height / 2; // 35
        Console.WriteLine($"target: {target.Name}, centre ({centerX}, {centerY})");
        foreach (var offset in new[] { 0, 20, 50 })
        {
            Console.WriteLine($"  predicted point off by {offset} px: click lands on {Hit(centerX + offset, centerY)}");
        }
        Console.WriteLine($"  by name from the tree: {ByName("Search button").Name}");

        // Toy cost of one observation: tokens, input price and delay are assumptions, not measurements.
        (string Name, int Tokens)[] observations = { ("screenshot", 1500), ("tree", 6000), ("both", 7500) };
        Console.WriteLine("per step (toy): tokens, dollars, seconds");
        foreach (var (name, tokens) in observations)
        {
            var dollars = tokens * PricePerMillion / 1e6;
            Console.WriteLine($"  {name}: {tokens} tokens, {F(dollars, 4)} dollars, {F(ModelSeconds(tokens) + ActionSeconds, 2)} s");
        }

        // Errors compound: a step needs the right target (grounding) and the right decision, assumed independent.
        const double grounding = 0.9, decision = 0.97;
        var step = grounding * decision;
        Console.WriteLine($"per-step success {F(step, 3)} (grounding {grounding.ToString(CultureInfo.InvariantCulture)} x decision {decision.ToString(CultureInfo.InvariantCulture)})");
        foreach (var n in new[] { 5, 10, 20 })
        {
            Console.WriteLine($"  {n} steps: task success {F(Math.Pow(step, n), 3)}");
        }
        var tokens10 = 1500 * 10;
        Console.WriteLine($"10 steps with screenshots: {tokens10} tokens, {F(tokens10 * PricePerMillion / 1e6, 3)} dollars, {F(10 * (ModelSeconds(1500) + ActionSeconds), 1)} s");
    }
}
