// Chunk count, indexing calls and the cost of one global question, on fixed numbers so that the output is the same every run.
using System;

public static class Program
{
    private static int ChunkCount(int tokens, int size, int overlap)
    {
        var stride = size - overlap;
        return tokens <= size ? 1 : (int)Math.Ceiling((tokens - size) / (double)stride) + 1;
    }

    public static void Main()
    {
        const int corpus = 1000000, size = 600, overlap = 100;
        var chunks = ChunkCount(corpus, size, overlap);
        Console.WriteLine($"{corpus} tokens in chunks of {size} with overlap {overlap}: {chunks} chunks, so at least {chunks} extraction calls");

        const int summaries = 320, summaryTokens = 500, perCall = 16;
        var mapCalls = (int)Math.Ceiling(summaries / (double)perCall);
        Console.WriteLine($"global question: {mapCalls} map calls + 1 reduce call = {mapCalls + 1} calls, {summaries * summaryTokens} tokens read");

        const int topK = 5;
        Console.WriteLine($"vector RAG question: 1 call, {topK * size} tokens read");

        foreach (var o in new[] { 0, 100, 200 })
            Console.WriteLine($"overlap {o}: {ChunkCount(corpus, size, o)} chunks");
    }
}
