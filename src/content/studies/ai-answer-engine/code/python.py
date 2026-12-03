# A first-token latency budget for three retrieval designs, and a citation check with a threshold, in Python.
# All times are milliseconds. The numbers are an example budget, not measurements.
REWRITE, INDEX, FETCH, RERANK, FIRST_TOKEN = 150, 120, 400, 80, 350
BUDGET = 1000


def sequential():
    # search the index, then fetch pages, one after the other
    return REWRITE + INDEX + FETCH + RERANK + FIRST_TOKEN


def parallel():
    # index and live fetch run together, the answer waits for the slower one
    return REWRITE + max(INDEX, FETCH) + RERANK + FIRST_TOKEN


def streamed():
    # start on the index results, and let the slow live page join the answer later
    return REWRITE + INDEX + RERANK + FIRST_TOKEN


def report(name, ms):
    verdict = f"{abs(ms - BUDGET)} ms {'over' if ms > BUDGET else 'under'} the {BUDGET} ms budget"
    print(f"{name}: first token after {ms} ms, {verdict}")


report("sequential retrieval", sequential())
report("parallel retrieval", parallel())
report("stream, slow page joins late", streamed())

# Citation check: the share of a claim's terms that appear in the passage it cites (a toy stand-in for a verifier model).
PASSAGES = {
    1: "eiffel tower 330 metres tall completed 1889 paris",
    2: "tower repainted every seven years 60 tonnes paint",
}
CLAIMS = [
    ("eiffel tower 330 metres tall", 1),
    ("completed 1889", 1),
    ("painted twenty tonnes", 2),
    ("tower repainted seven paris", 2),
]


def support(claim, passage_id):
    words = set(PASSAGES[passage_id].split())
    terms = claim.split()
    return 100 * sum(1 for t in terms if t in words) // len(terms)


scores = [support(text, pid) for text, pid in CLAIMS]
for i, (score, (text, pid)) in enumerate(zip(scores, CLAIMS), start=1):
    print(f"claim {i} cites [{pid}]: {score} percent of its terms are in the passage")

for threshold in (60, 80):
    dropped = [str(i) for i, score in enumerate(scores, start=1) if score < threshold]
    print(f"threshold {threshold}: kept {len(CLAIMS) - len(dropped)} of {len(CLAIMS)} claims, dropped claims: {', '.join(dropped)}")
