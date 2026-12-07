# Lazy Initialization in Python. The race demo is single-threaded: a tiny scheduler replays a fixed
# order of steps, so the interleaving is the same on every run. Real code would use a lock around the build
# (functools.cache alone does not stop two threads from both building) or a module-level initializer.


class Lazy:
    def __init__(self, name, cost):
        self._name = name
        self._cost = cost
        self._value = None
        self.builds = 0
        self.paid = 0

    def get(self):
        """Check and build are one step here, which is what a lock (or a lazy type) gives you."""
        if self._value is not None:
            print(f"{self._name}: cached")
            return self._value
        print(f"{self._name}: build (cost {self._cost})")
        self.builds += 1
        self.paid += self._cost
        self._value = {"name": self._name}
        return self._value

    # The unsafe halves, used only by the scheduler below
    def is_empty(self):
        return self._value is None

    def build_now(self, who):
        print(f"{who} builds {self._name} (cost {self._cost})")
        self.builds += 1
        self.paid += self._cost
        self._value = {"name": self._name}  # Overwrites an instance another thread may already hold


print("-- lazy: first use builds, later uses reuse")
services = [Lazy("search index", 50), Lazy("report engine", 80), Lazy("pdf renderer", 120)]
print("startup: nothing built, cost paid 0")
services[0].get()
services[0].get()
paid = sum(s.paid for s in services)
print(f"cost paid {paid}, cost avoided {80 + 120} (report engine and pdf renderer never used)")

print("-- race: naive check then build, fixed interleaving")
naive = Lazy("report engine", 80)
saw_empty = {}
schedule = [("A", "check"), ("B", "check"), ("A", "build"), ("B", "build")]
for who, step in schedule:
    if step == "check":
        saw_empty[who] = naive.is_empty()
        print(f"{who} checks: {'empty' if saw_empty[who] else 'cached'}")
    elif saw_empty[who]:
        naive.build_now(who)
print(f"builds {naive.builds}, cost paid {naive.paid}, and the first instance is overwritten")

print("-- fixed: check and build as one step, like holding a lock")
safe = Lazy("report engine", 80)
for who in ["A", "B"]:
    print(f"{who} gets ", end="")
    safe.get()
print(f"builds {safe.builds}, cost paid {safe.paid}")
