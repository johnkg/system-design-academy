# Chunking with overlap, reciprocal rank fusion and re-ranking cost, on fixed numbers so that the output is the same every run.
import math


def chunk_stats(length, size, overlap):
    """Number of chunks and total stored tokens when each chunk repeats `overlap` tokens of the previous one."""
    stride = size - overlap
    count = 1 if length <= size else math.ceil((length - size) / stride) + 1
    last_start = (count - 1) * stride
    stored = (count - 1) * size + (length - last_start)
    return count, stored


for size, overlap in ((200, 50), (200, 0), (400, 50)):
    count, stored = chunk_stats(2000, size, overlap)
    print(f"2000 tokens, chunk {size}, overlap {overlap}: {count} chunks, {stored} tokens stored ({100 * (stored - 2000) / 2000:.1f}% extra)")


def reciprocal_rank_fusion(rankings, k=60):
    scores = {}
    for ranking in rankings:
        for rank, doc in enumerate(ranking, start=1):
            scores[doc] = scores.get(doc, 0.0) + 1 / (k + rank)
    return sorted(scores.items(), key=lambda item: -item[1])


keyword_list = ["d1", "d2", "d3"]
embedding_list = ["d3", "d1", "d4"]
print("fused: " + ", ".join(f"{doc} {score:.4f}" for doc, score in reciprocal_rank_fusion([keyword_list, embedding_list])))

CANDIDATES, MS_PER_PAIR = 100, 5
print(f"re-ranking {CANDIDATES} candidates one after another: {CANDIDATES * MS_PER_PAIR} ms")
