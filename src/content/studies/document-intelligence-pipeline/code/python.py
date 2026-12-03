# Page cost for three routing designs, a total cross-check, duplicate detection and an auto-accept threshold, in Python.
# The prices and rates are an example, not measurements. Money is in whole units (micro-dollars, cents) to keep the output exact.
NATIVE, OCR, LAYOUT, LLM = 20, 1500, 400, 4500  # micro-dollars per page


def fnv1a(text):
    # a small stand-in for the content hash; real intake uses a cryptographic hash of the file bytes
    h = 2166136261
    for b in text.encode():
        h ^= b
        h = (h * 16777619) & 0xFFFFFFFF
    return h


uploads = ["inv-1001 acme 249.99", "inv-1002 globex 80.00", "inv-1001 acme 249.99",
           "contract-77 initech", "inv-1002 globex 80.00", "inv-1003 acme 15.50"]
seen = set()
unique = 0
for u in uploads:
    h = fnv1a(u)
    if h not in seen:
        seen.add(h)
        unique += 1
print(f"uploads {len(uploads)}, unique {unique}, duplicates skipped {len(uploads) - unique}")


def per_page(scanned, ocr_native, llm_percent):
    text = OCR if (scanned or ocr_native) else NATIVE
    return text + LAYOUT + LLM * llm_percent // 100


def cents_per_1000(scanned_percent, ocr_native, llm_percent):
    blended = (scanned_percent * per_page(True, ocr_native, llm_percent)
               + (100 - scanned_percent) * per_page(False, ocr_native, llm_percent)) // 100
    return blended // 10  # micro-dollars per page to cents per 1000 pages


def dollars(cents):
    return f"${cents // 100}.{cents % 100:02d}"


print(f"OCR every page, model on every page: {dollars(cents_per_1000(40, True, 100))} per 1000 pages")
print(f"native text when present: {dollars(cents_per_1000(40, False, 100))} per 1000 pages")
print(f"native text, model only on 50% of pages: {dollars(cents_per_1000(40, False, 50))} per 1000 pages")


def check_total(name, lines, tax, stated):
    expected = sum(lines) + tax
    diff = abs(stated - expected)
    status = "ok" if diff <= 1 else "send to review"
    print(f"{name}: lines {sum(lines)} + tax {tax} = {expected}, stated {stated}, difference {diff} cents, {status}")


check_total("invoice A", [12500, 4999, 7500], 2000, 26999)
check_total("invoice B", [12500, 4999, 7500], 2000, 26899)

# Confidence buckets per 10,000 fields: share, wrong fields per 1000 in the bucket, and the lowest score in the bucket.
SHARE = [7000, 1800, 700, 300, 160, 40]
ERR = [1, 5, 20, 80, 250, 500]
LOWER = [99, 95, 90, 80, 60, 0]


def at(threshold, err_factor):
    accepted = review = wrong = 0
    for i in range(len(SHARE)):
        if LOWER[i] >= threshold:
            accepted += SHARE[i]
            wrong += SHARE[i] * ERR[i] * err_factor // 1000
        else:
            review += SHARE[i]
    return accepted * 10, review * 10, wrong * 10  # per 100,000 fields


for t in (99, 95, 90):
    a, r, w = at(t, 1)
    print(f"threshold {t}: auto-accepted {a}, to review {r}, wrong shipped {w}")
a, r, w = at(95, 2)
print(f"threshold 95, overconfident scores: auto-accepted {a}, to review {r}, wrong shipped {w}")
