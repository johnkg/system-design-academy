// Service Locator in C#: a registry that hands out services by key.
// Shown next to constructor injection, which is usually the better choice.
using System;
using System.Collections.Generic;

interface ILogger { void Log(string message); }
interface IMailer { void Send(string to, string text); }

class ConsoleLogger : ILogger
{
    public void Log(string message) => Console.WriteLine($"log: {message}");
}

class SmtpMailer : IMailer
{
    public void Send(string to, string text) => Console.WriteLine($"smtp: sending '{text}' to {to}");
}

class FakeMailer : IMailer
{
    public List<string> Sent { get; } = new();
    public void Send(string to, string text) => Sent.Add($"{to}: {text}");
}

static class ServiceLocator
{
    static readonly Dictionary<string, object> services = new();

    public static void Register(string key, object service) => services[key] = service;

    public static T Resolve<T>(string key)
    {
        if (!services.TryGetValue(key, out var service))
            throw new InvalidOperationException($"no service registered for '{key}'");
        return (T)service;
    }

    public static void Reset() => services.Clear();
}

// Locator style: the constructor says nothing, the dependencies are looked up inside the method
class OrderService
{
    public void Place(int id, string email)
    {
        var logger = ServiceLocator.Resolve<ILogger>("logger");
        var mailer = ServiceLocator.Resolve<IMailer>("mailer");
        logger.Log($"placing order {id}");
        mailer.Send(email, $"receipt for order {id}");
    }
}

// Injection style: the constructor lists exactly what the class needs
class InjectedOrderService
{
    readonly ILogger logger;
    readonly IMailer mailer;

    public InjectedOrderService(ILogger logger, IMailer mailer)
    {
        this.logger = logger;
        this.mailer = mailer;
    }

    public void Place(int id, string email)
    {
        logger.Log($"placing order {id}");
        mailer.Send(email, $"receipt for order {id}");
    }
}

class Program
{
    static void Main()
    {
        Console.WriteLine("app: register services, then place an order");
        ServiceLocator.Register("logger", new ConsoleLogger());
        ServiceLocator.Register("mailer", new SmtpMailer());
        new OrderService().Place(1, "ann@example.com");

        Console.WriteLine("test: swap in a fake mailer");
        var fake = new FakeMailer();
        ServiceLocator.Register("mailer", fake);
        new OrderService().Place(2, "ann@example.com");
        Console.WriteLine($"fake mailer captured: {string.Join("; ", fake.Sent)}");

        Console.WriteLine("hidden dependency: reset the registry, then place an order");
        ServiceLocator.Reset();
        try
        {
            new OrderService().Place(3, "ann@example.com");
        }
        catch (InvalidOperationException e)
        {
            Console.WriteLine($"error: {e.Message}");
        }

        Console.WriteLine("constructor injection: the needs are in the signature");
        var fake2 = new FakeMailer();
        new InjectedOrderService(new ConsoleLogger(), fake2).Place(4, "ann@example.com");
        Console.WriteLine($"fake mailer captured: {string.Join("; ", fake2.Sent)}");
    }
}
