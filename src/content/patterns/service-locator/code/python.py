# Service Locator in Python: a registry that hands out services by key.
# Shown next to constructor injection, which is usually the better choice.


class SmtpMailer:
    def send(self, to, text):
        print(f"smtp: sending '{text}' to {to}")


class FakeMailer:
    def __init__(self):
        self.sent = []

    def send(self, to, text):
        self.sent.append(f"{to}: {text}")


class ConsoleLogger:
    def log(self, message):
        print(f"log: {message}")


class ServiceLocator:
    _services = {}

    @classmethod
    def register(cls, key, service):
        cls._services[key] = service

    @classmethod
    def resolve(cls, key):
        if key not in cls._services:
            raise LookupError(f"no service registered for '{key}'")
        return cls._services[key]

    @classmethod
    def reset(cls):
        cls._services.clear()


# Locator style: the constructor says nothing, the dependencies are looked up inside the method
class OrderService:
    def place(self, order_id, email):
        logger = ServiceLocator.resolve("logger")
        mailer = ServiceLocator.resolve("mailer")
        logger.log(f"placing order {order_id}")
        mailer.send(email, f"receipt for order {order_id}")


# Injection style: the constructor lists exactly what the class needs
class InjectedOrderService:
    def __init__(self, logger, mailer):
        self.logger = logger
        self.mailer = mailer

    def place(self, order_id, email):
        self.logger.log(f"placing order {order_id}")
        self.mailer.send(email, f"receipt for order {order_id}")


print("app: register services, then place an order")
ServiceLocator.register("logger", ConsoleLogger())
ServiceLocator.register("mailer", SmtpMailer())
OrderService().place(1, "ann@example.com")

print("test: swap in a fake mailer")
fake = FakeMailer()
ServiceLocator.register("mailer", fake)
OrderService().place(2, "ann@example.com")
print(f"fake mailer captured: {'; '.join(fake.sent)}")

print("hidden dependency: reset the registry, then place an order")
ServiceLocator.reset()
try:
    OrderService().place(3, "ann@example.com")
except LookupError as e:
    print(f"error: {e}")

print("constructor injection: the needs are in the signature")
fake2 = FakeMailer()
InjectedOrderService(ConsoleLogger(), fake2).place(4, "ann@example.com")
print(f"fake mailer captured: {'; '.join(fake2.sent)}")
