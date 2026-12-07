# Without the pattern: the service creates its own mailer, so nothing can be swapped for a test.


class SmtpMailer:
    def send(self, to, text):
        print(f"smtp: sending '{text}' to {to}")


class OrderService:
    def place(self, order_id, email):
        mailer = SmtpMailer()  # Hard-wired: always the real one
        mailer.send(email, f"receipt for order {order_id}")


print("test: place an order")
OrderService().place(1, "ann@example.com")
print("the test used the real mailer, and there is no way to swap it")
