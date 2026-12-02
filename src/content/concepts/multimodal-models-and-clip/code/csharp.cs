// Image patches and a CLIP-style matching loss, on fixed numbers so that the output is the same every run.
using System;
using System.Globalization;
using System.Linq;

public static class Program
{
    private const double Temperature = 0.5;

    private static string F(double x) => x.ToString("F3", CultureInfo.InvariantCulture);

    private static double[] Softmax(double[] values)
    {
        var exps = values.Select(v => Math.Exp(v / Temperature)).ToArray();
        var total = exps.Sum();
        return exps.Select(e => e / total).ToArray();
    }

    public static void Main()
    {
        const int side = 224, patch = 16;
        var patches = (side / patch) * (side / patch);
        var positions = patches + 1; // plus the learnable class token
        Console.WriteLine($"{side} x {side} image with {patch} x {patch} patches: {patches} patches, {positions} positions");
        Console.WriteLine($"attention scores per head per layer: {positions * positions}");

        // Similarity of each image (row) with each caption (column); the right pairs are on the diagonal.
        double[][] similarity = { new[] { 0.9, 0.2, 0.1 }, new[] { 0.1, 0.8, 0.3 }, new[] { 0.2, 0.1, 0.7 } };
        var n = similarity.Length;
        var byImage = similarity.Select(Softmax).ToArray(); // which caption belongs to this image
        var byCaption = Enumerable.Range(0, n).Select(j => Softmax(similarity.Select(row => row[j]).ToArray())).ToArray(); // which image belongs to this caption
        Console.WriteLine("right caption for each image: " + string.Join(", ", Enumerable.Range(0, n).Select(i => F(byImage[i][i]))));
        var imageLoss = -Enumerable.Range(0, n).Sum(i => Math.Log(byImage[i][i])) / n;
        var captionLoss = -Enumerable.Range(0, n).Sum(j => Math.Log(byCaption[j][j])) / n;
        Console.WriteLine($"loss: image to caption {F(imageLoss)}, caption to image {F(captionLoss)}, average {F((imageLoss + captionLoss) / 2)}");

        // Zero-shot classification: the class whose text vector is closest to the image vector wins.
        string[] classes = { "dog", "cat", "car" };
        var probs = Softmax(new[] { 0.8, 0.3, 0.1 });
        var best = Array.IndexOf(probs, probs.Max());
        Console.WriteLine("zero-shot: " + string.Join(", ", classes.Select((c, i) => $"{c} {F(probs[i])}")) + $" -> {classes[best]}");
    }
}
