// Without the pattern: every load builds a new object, even for the same row.
using System;
using System.Collections.Generic;

public static class Program
{
    private static readonly Dictionary<int, (string Name, int Balance)> Rows = new() { [1] = ("Ada", 100) };
    private static int _queries;

    public static void Main()
    {
        var a = Load(1); // one part of the code loads the account
        var b = Load(1); // another part loads it again: a second object for the same row
        Console.WriteLine($"Same object: {(ReferenceEquals(a, b) ? "true" : "false")}");

        a.Balance += 50; // a deposit
        b.Balance -= 30; // a withdrawal, on the other copy
        Save(a);
        Save(b); // overwrites the deposit
        Console.WriteLine($"Queries: {_queries}");
        Console.WriteLine($"Saved balance: {Rows[1].Balance}"); // 70, but 120 was expected
    }

    private static Account Load(int id)
    {
        _queries++;
        return new Account { Id = id, Name = Rows[id].Name, Balance = Rows[id].Balance };
    }

    private static void Save(Account account) => Rows[account.Id] = (account.Name, account.Balance);
}

public class Account
{
    public int Id;
    public string Name = "";
    public int Balance;
}
