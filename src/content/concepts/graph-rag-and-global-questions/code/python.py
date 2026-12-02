# Chunk count, indexing calls and the cost of one global question, on fixed numbers so that the output is the same every run.
import math


def chunk_count(tokens, size, overlap):
    stride = size - overlap
    return 1 if tokens <= size else math.ceil((tokens - size) / stride) + 1


CORPUS, SIZE, OVERLAP = 1_000_000, 600, 100
chunks = chunk_count(CORPUS, SIZE, OVERLAP)
print(f"{CORPUS} tokens in chunks of {SIZE} with overlap {OVERLAP}: {chunks} chunks, so at least {chunks} extraction calls")

SUMMARIES, SUMMARY_TOKENS, PER_CALL = 320, 500, 16
map_calls = math.ceil(SUMMARIES / PER_CALL)
print(f"global question: {map_calls} map calls + 1 reduce call = {map_calls + 1} calls, {SUMMARIES * SUMMARY_TOKENS} tokens read")

TOP_K = 5
print(f"vector RAG question: 1 call, {TOP_K * SIZE} tokens read")

for overlap in (0, 100, 200):
    print(f"overlap {overlap}: {chunk_count(CORPUS, SIZE, overlap)} chunks")
