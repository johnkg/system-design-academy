// Cells and shuffle sharding with fixed toy numbers: 1000 customers, no randomness.
using System;

public static class Program
{
    const int Customers = 1000;

    static long Hash(long id) => (id * 2654435761L) % 4294967296L;
    static long CellOf(long id, long cells) => (Hash(id) / 65536) % cells;

    static int CountIn(long cells, long cell)
    {
        int n = 0;
        for (long id = 0; id < Customers; id++) if (CellOf(id, cells) == cell) n++;
        return n;
    }

    static double Choose(int n, int k)
    {
        double r = 1;
        for (int i = 1; i <= k; i++) r = (r * (n - k + i)) / i;
        return r;
    }

    public static void Main()
    {
        // 1. One cell fails: the customers mapped to it are affected, the others are not.
        foreach (int cells in new[] { 1, 2, 4, 8, 16 })
        {
            int hit = CountIn(cells, 0);
            Console.WriteLine($"cells {cells}: cell 0 fails, {hit} of {Customers} customers affected ({(double)hit / Customers:F3})");
        }

        // 2. A bad version that breaks its cell, rolled out to 8 cells.
        int first = CountIn(8, 0);
        Console.WriteLine($"bad deploy, all at once: {Customers} affected; one cell first: {first} affected, deploy stops");

        // 3. Cost of duplicated capacity: demand 800 units, 100 per worker, 25% headroom, 1 spare worker per cell.
        int demand = 800;
        foreach (int cells in new[] { 1, 2, 4, 8, 16 })
        {
            int a = demand * 125;
            int b = cells * 100 * 100;
            int perCell = (a + b - 1) / b + 1;
            Console.WriteLine($"cells {cells}: {perCell} workers per cell, {perCell * cells} workers in total");
        }

        // 4. Shuffle sharding: 8 workers, each customer gets a shard of 2.
        double shards = Choose(8, 2);
        double overlap = 1 - Choose(6, 2) / shards;
        Console.WriteLine($"8 workers, shard of 2: {shards} shards, two customers share both workers with probability {1 / shards:F3}, share at least one with {overlap:F3}");
        Console.WriteLine($"100 workers, shard of 5: {Choose(100, 5)} shards");

        // 5. A poison-pill request from one customer kills every worker it reaches (expected values over 999 other customers).
        Console.WriteLine($"poison pill, 8 cells: {CountIn(8, 0)} customers in its cell lose service");
        Console.WriteLine($"poison pill, shuffle sharding: {999 * (1 / shards):F3} others lose all workers, {999 * overlap:F3} others lose at least one");
    }
}
