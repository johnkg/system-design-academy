# AI depth, round 2: design

## Intent and why
Round 1 added the theory area and the main practice topics. A recon on 2026-12-02 showed the gaps that remain: how models are made cheaper and faster (mixture of experts, memory-efficient attention, speculative decoding), how they reason and are aligned (chain of thought and test-time compute, RLHF and DPO), other modalities (CLIP and diffusion), and the parts of a RAG system and of evaluation that the existing pages only mention (chunking and reranking, judges and contamination). Guardrails, model evaluation and drift, and a basic RLHF section already exist and are not repeated.

## Goals
- 9 concepts: 6 in `aifoundations` (mixture-of-experts, flash-attention-and-memory-efficient-attention, chain-of-thought-and-test-time-compute, alignment-rlhf-dpo-and-reward-hacking, multimodal-models-and-clip, diffusion-models) and 3 in `aiml` (chunking-reranking-and-hybrid-retrieval, llm-as-judge-and-benchmark-contamination, speculative-decoding).
- 1 case study: ai-customer-support-assistant (RAG, tools, evaluation, human hand-off).
- 1 path, "How models get smarter and cheaper", links from existing pages, a compare entry, changelog and PLAN.md counts.
- Every page cites primary sources (arXiv), fact-checked by independent reviewers before the `factChecked` date is set.

## Non-goals
- No safety or general-evaluation concept (they exist). No claims about named commercial models' internals, prices or scores.

## Anti-goals
- A page that states a finding its paper does not support, or presents a toy model as measurement.
- Repeating KV cache, batching, RAG or embeddings instead of linking to them.

## Constraints
Same as round 1: three-language samples print identical output; exactly 3 quiz questions with 4 options; no em or en dashes in site copy; every number in a "how to try it" list is shown by the simulation; PLAN.md counts must match.

## Approaches
1. Same format as round 1, concept by concept, native authoring, independent reviewers per batch (picked: proven pipeline, least new risk).
2. Papers-only summaries without simulations. Rejected: the site's value is the playgrounds.
3. A bigger round (15 or more pages). Rejected: review cost grows faster than value.

## Left to the builder
Exact example numbers, playground controls and quiz wording, within the constraints above.
