# Monitor Object in Python. threading.Condition bundles a lock with wait and notify. This demo calls the monitor
# from one thread in a fixed order so the output never changes, and a buyer that must wait is queued by name
# instead of blocking. The lock is real; the demo does not prove thread safety, it shows the structure.
import threading


class TicketCounter:  # The monitor object: state, lock and condition live together
    def __init__(self, tickets: int) -> None:
        self._tickets = tickets  # Shared state, reachable only through the methods below
        self._lock = threading.RLock()  # The monitor lock
        self._available = threading.Condition(self._lock)  # The monitor condition "tickets available"
        self._waiting: list[str] = []

    def buy(self, name: str) -> None:  # Synchronized method: holds the monitor lock for its whole body
        with self._lock:
            if self._tickets == 0:
                self._waiting.append(name)  # a real buyer would call self._available.wait() here
                print(f"{name} must wait (0 left)")
                return
            self._tickets -= 1
            print(f"{name} bought ({self._tickets} left)")

    def refill(self, count: int) -> None:  # Synchronized method that changes the state and signals the condition
        with self._lock:
            self._tickets += count
            print(f"refilled {count} ({self._tickets} left)")
            self._available.notify_all()  # wakes real waiters; here the queue below plays their part
            while self._waiting and self._tickets > 0:  # each woken buyer re-checks the state
                name = self._waiting.pop(0)
                self._tickets -= 1
                print(f"{name} woken, bought ({self._tickets} left)")

    @property
    def left(self) -> int:
        with self._lock:
            return self._tickets


counter = TicketCounter(1)
counter.buy("A")
counter.buy("B")
counter.refill(2)
print(f"sold 2 tickets of 3 supplied ({counter.left} left)")
