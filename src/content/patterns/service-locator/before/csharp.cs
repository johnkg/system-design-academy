// Without the pattern: the service creates its own mailer, so nothing can be swapped for a test.
using System;

class SmtpMailer
{
    public void Send(string to, string text) => Console.WriteLine($"smtp: sending '{text}' to {to}");
}

class OrderService
{
    public void Place(int id, string email)
    {
        var mailer = new SmtpMailer(); // Hard-wired: always the real one
        mailer.Send(email, $"receipt for order {id}");
    }
}

class Program
{
    static void Main()
    {
        Console.WriteLine("test: place an order");
        new OrderService().Place(1, "ann@example.com");
        Console.WriteLine("the test used the real mailer, and there is no way to swap it");
    }
}
