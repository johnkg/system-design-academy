// Service Locator in JavaScript: a registry that hands out services by key.
// Shown next to constructor injection, which is usually the better choice.

class SmtpMailer {
  send(to, text) { console.log(`smtp: sending '${text}' to ${to}`); }
}
class FakeMailer {
  sent = [];
  send(to, text) { this.sent.push(`${to}: ${text}`); }
}
class ConsoleLogger {
  log(message) { console.log(`log: ${message}`); }
}

class ServiceLocator {
  static #services = new Map();

  static register(key, service) { ServiceLocator.#services.set(key, service); }

  static resolve(key) {
    if (!ServiceLocator.#services.has(key)) throw new Error(`no service registered for '${key}'`);
    return ServiceLocator.#services.get(key);
  }

  static reset() { ServiceLocator.#services.clear(); }
}

// Locator style: the constructor says nothing, the dependencies are looked up inside the method
class OrderService {
  place(id, email) {
    const logger = ServiceLocator.resolve("logger");
    const mailer = ServiceLocator.resolve("mailer");
    logger.log(`placing order ${id}`);
    mailer.send(email, `receipt for order ${id}`);
  }
}

// Injection style: the constructor lists exactly what the class needs
class InjectedOrderService {
  constructor(logger, mailer) {
    this.logger = logger;
    this.mailer = mailer;
  }
  place(id, email) {
    this.logger.log(`placing order ${id}`);
    this.mailer.send(email, `receipt for order ${id}`);
  }
}

console.log("app: register services, then place an order");
ServiceLocator.register("logger", new ConsoleLogger());
ServiceLocator.register("mailer", new SmtpMailer());
new OrderService().place(1, "ann@example.com");

console.log("test: swap in a fake mailer");
const fake = new FakeMailer();
ServiceLocator.register("mailer", fake);
new OrderService().place(2, "ann@example.com");
console.log(`fake mailer captured: ${fake.sent.join("; ")}`);

console.log("hidden dependency: reset the registry, then place an order");
ServiceLocator.reset();
try {
  new OrderService().place(3, "ann@example.com");
} catch (e) {
  console.log(`error: ${e.message}`);
}

console.log("constructor injection: the needs are in the signature");
const fake2 = new FakeMailer();
new InjectedOrderService(new ConsoleLogger(), fake2).place(4, "ann@example.com");
console.log(`fake mailer captured: ${fake2.sent.join("; ")}`);
