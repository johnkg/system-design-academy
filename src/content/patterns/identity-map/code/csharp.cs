// Identity Map in C#. One session, one object per row.
using System;
using System.Collections.Generic;

public static class Program
{
    private static string Flag(bool value) => value ? "true" : "false";

    public static void Main()
    {
        var db = new Database();
        var session = new Session(db);
        var a = session.Get(1);
        var b = session.Get(1);
        Console.WriteLine($"Same object in one session: {Flag(ReferenceEquals(a, b))}");

        var other = new Session(db); // another session has its own map
        var c = other.Get(1);
        Console.WriteLine($"Same object across sessions: {Flag(ReferenceEquals(a, c))}");

        a.Balance += 50; // a deposit
        b.Balance -= 30; // a withdrawal: the same object, so both edits count
        session.Save();
        Console.WriteLine($"Queries: {db.Queries}");
        Console.WriteLine($"Saved balance: {db.Rows[1].Balance}");
        Console.WriteLine($"Other session still sees: {other.Get(1).Balance}"); // stale until it reloads
    }
}

public class Account
{
    public int Id;
    public string Name = "";
    public int Balance;
}

public class Database // Data store: counts how often it is asked for a row
{
    public Dictionary<int, (string Name, int Balance)> Rows = new() { [1] = ("Ada", 100) };
    public int Queries;

    public Account Read(int id)
    {
        Queries++;
        return new Account { Id = id, Name = Rows[id].Name, Balance = Rows[id].Balance };
    }

    public void Write(int id, Account row) => Rows[id] = (row.Name, row.Balance);
}

public class Session(Database db) // One unit of work: it owns the identity map, and dies with it
{
    private readonly Dictionary<int, Account> _loaded = new(); // id -> the one object for that row, in this session only

    public Account Get(int id)
    {
        if (!_loaded.ContainsKey(id)) _loaded[id] = db.Read(id); // only a miss reaches the database
        return _loaded[id];
    }

    public void Save() // writes every loaded object back
    {
        foreach (var (id, account) in _loaded) db.Write(id, account);
    }
}
