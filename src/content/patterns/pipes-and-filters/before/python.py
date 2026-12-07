# Without the pattern: one function does every step, and the audit job gets its own copy.
import json

lines = ["  ERROR Disk full ", "", "# rotated at midnight", "info started", "ERROR disk full", "   ", "Info Started"]


def clean_for_analysis(items):
    seen = set()
    out = []
    for raw in items:
        line = raw.strip()
        if line == "":
            continue
        lower = line.lower()
        if lower in seen:
            continue
        seen.add(lower)
        out.append(lower)
    return out


# Copy of the function above, with the dedupe step cut out. The two copies will drift apart.
def clean_for_audit(items):
    out = []
    for raw in items:
        line = raw.strip()
        if line == "":
            continue
        out.append(line.lower())
    return out


print(f"analysis: {json.dumps(clean_for_analysis(lines), separators=(',', ':'))}")
print(f"audit: {json.dumps(clean_for_audit(lines), separators=(',', ':'))}")
