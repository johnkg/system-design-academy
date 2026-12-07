// Without the pattern: the service creates its own mailer, so nothing can be swapped for a test.

class SmtpMailer {
  send(to, text) {
    console.log(`smtp: sending '${text}' to ${to}`);
  }
}

class OrderService {
  place(id, email) {
    const mailer = new SmtpMailer(); // Hard-wired: always the real one
    mailer.send(email, `receipt for order ${id}`);
  }
}

console.log("test: place an order");
new OrderService().place(1, "ann@example.com");
console.log("the test used the real mailer, and there is no way to swap it");
