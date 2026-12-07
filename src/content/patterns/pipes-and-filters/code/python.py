# Pipes and Filters in Python. Each filter takes a list of lines and returns a list (batch style).
# Generator functions (yield) would stream one item at a time instead, but a filter like dedupe needs state and a sort needs all input.
import json


class Filter:
    def __init__(self, name, apply):
        self.name = name
        self.apply = apply


trim = Filter("trim", lambda items: [s.strip() for s in items])
drop_blank = Filter("dropBlank", lambda items: [s for s in items if s != ""])
lowercase = Filter("lowercase", lambda items: [s.lower() for s in items])
dedupe = Filter("dedupe", lambda items: list(dict.fromkeys(items)))  # Keeps a set of seen lines: needs state, but could still stream


class Pipeline:
    def __init__(self):
        self._filters = []

    def add(self, flt):
        self._filters.append(flt)
        return self  # Allows chaining: Pipeline().add(a).add(b)

    def run(self, label, items):
        current = items
        for f in self._filters:
            current = f.apply(current)  # The output of one filter is the input of the next
            print(f"[{label}] {f.name} -> {len(current)} lines")
        return current


lines = ["  ERROR Disk full ", "", "# rotated at midnight", "info started", "ERROR disk full", "   ", "Info Started"]

analysis = Pipeline().add(trim).add(drop_blank).add(lowercase).add(dedupe)
audit = Pipeline().add(trim).add(drop_blank).add(lowercase)  # Same filters, no dedupe

print(f"analysis: {json.dumps(analysis.run('analysis', lines), separators=(',', ':'))}")
print(f"audit: {json.dumps(audit.run('audit', lines), separators=(',', ':'))}")
