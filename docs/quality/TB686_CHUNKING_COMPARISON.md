# TB-686 chunking comparison

**November 30, 2026. Did not pass the offline gate. Keep simple chunking as the default.**

Ran the two unmodified ArchLucid C# chunkers from [master at 0561ef48](https://github.com/joefrancisGA/ArchLucid/commit/0561ef48a609b526a9e36251fdf060d6b23cebcc) on 12 repository Markdown documents. Each index received the same documents and 36 paraphrased queries with uniquely located source passages. The default settings were 1,200 characters and 150-character overlap where supported by each strategy.

## Results

| Measure | Simple | Structure-aware |
| --- | ---: | ---: |
| Expected passage in top five | 24/36 (66.7%) | 25/36 (69.4%) |
| Expected passage at rank one | 13/36 | 11/36 |
| Mean reciprocal rank, first ten results | 0.477 | 0.477 |
| Expected passage intact in at least one chunk | 36/36 | 36/36 |
| TF-IDF sensitivity check, top five | 31/36 | 32/36 |
| Indexed chunks | 139 | 162 |
| Raw MiniLM wordpieces before truncation | 45,584 | 40,922 |
| Chunks exceeding the model's 254-content-token window | 106 | 82 |
| Wordpieces omitted by embedding truncation | 12,506 | 7,492 |
| Whole-corpus chunking median | 0.039 ms | 0.476 ms |
| Whole-index embedding median, warm local CPU | 10.72 s | 11.88 s |
| Exact local vector ranking p95, excluding query embedding | 44.5 µs | 20.9 µs |

Net top-five change +2.8 percentage points, with 3 gains and 2 losses. The paired document-bootstrap 95% interval is -8.3 to +13.9 points. Raw token volume changed -10.2%. Token volume is a proxy for embedding work, not an Azure billing estimate.

Of the 8 predesignated must-pass cases, simple retrieved 6 in the top five and structure-aware retrieved 6. A must-pass miss shared by both strategies is not a new regression.

## Criteria fixed before scoring

| Offline gate | Result |
| --- | --- |
| Gain ≥ 5 percentage points | Fail |
| Lower endpoint of paired 95% interval above zero | Fail |
| Candidate hit rate ≥ 85% | Fail |
| No lost top-five hit on a must-pass query | Pass |
| Candidate raw token increase ≤ 20% | Pass |

The decision applies to this offline cohort only. This did not run hosted Azure search, Azure OpenAI embeddings, final-answer generation or a full CI build. It does not validate answer faithfulness, production latency or customer cost, and it does not complete TB-595.

## Method and controls

- Ranked independently with exact cosine using the repository's [IR harness search implementation](https://github.com/joefrancisGA/ArchLucid/blob/0561ef48a609b526a9e36251fdf060d6b23cebcc/scripts/ci/eval_retrieval_ir.py). Used the same frozen [MiniLM model and tokenizer](https://huggingface.co/sentence-transformers/all-MiniLM-L6-v2/tree/1110a243fdf4706b3f48f1d95db1a4f5529b4d41) locally through ONNX Runtime 1.23.2 and tokenizers 0.22.2. Capped sequences at 256 tokens, mean-pooled with the attention mask and L2-normalized. No corpus text left the workspace for embedding. The separate lexical sensitivity check used a fixed unigram/bigram TF-IDF vocabulary fit on the original documents, not either chunked index.
- A hit had to contain the entire preselected passage, case-folded and whitespace-normalized, in the correct source document. This avoids unstable chunk IDs and duplicate overlapping chunks counting as separate successes. Query outcomes were paired by document for 20,000 bootstrap draws (seed 686595). The cohort was constructed from documentation for this offline experiment, not sampled from production traffic or independently adjudicated.
- The built-in golden-fixture run also passed in enforcement mode. Those precomputed vectors are a regression control for the evaluator, not evidence about changing the chunk boundaries.

## Per-query evidence rank

A dash means the labeled passage was outside the top ten or not intact in that index. Asterisk marks a must-pass case. The labeled passage must remain within one chunk to count.

| Case | Query | Source | Simple | Structure-aware |
| --- | --- | --- | ---: | ---: |
| 01 * | If one analysis step returns a result after its timer, can the downstream step proceed or the whole run show success? | [FND074](https://github.com/joefrancisGA/ArchLucid/blob/0561ef48a609b526a9e36251fdf060d6b23cebcc/docs/library/FND074_BOUNDED_ANALYSIS_EXECUTION.md) | — | — |
| 02 | Does queued Authority processing get more time when the message gets delivered again after waiting? | [FND074](https://github.com/joefrancisGA/ArchLucid/blob/0561ef48a609b526a9e36251fdf060d6b23cebcc/docs/library/FND074_BOUNDED_ANALYSIS_EXECUTION.md) | 1 | 3 |
| 03 | Which SecureNow post-capture lookup can the coordinator try again and under what type of database error? | [FND074](https://github.com/joefrancisGA/ArchLucid/blob/0561ef48a609b526a9e36251fdf060d6b23cebcc/docs/library/FND074_BOUNDED_ANALYSIS_EXECUTION.md) | 1 | 2 |
| 04 * | What stops a replaced worker with an expired claim from saving authoritative results? | [FND075](https://github.com/joefrancisGA/ArchLucid/blob/0561ef48a609b526a9e36251fdf060d6b23cebcc/docs/library/FND075_DURABLE_ANALYSIS_RECOVERY.md) | 3 | 2 |
| 05 | Can the SecureNow job switch from the incremental plan to a fresh full plan when resumed after a crash? | [FND075](https://github.com/joefrancisGA/ArchLucid/blob/0561ef48a609b526a9e36251fdf060d6b23cebcc/docs/library/FND075_DURABLE_ANALYSIS_RECOVERY.md) | 6 | 1 |
| 06 | Do recovery switches for Authority and SecureNow get enabled together by default? | [FND075](https://github.com/joefrancisGA/ArchLucid/blob/0561ef48a609b526a9e36251fdf060d6b23cebcc/docs/library/FND075_DURABLE_ANALYSIS_RECOVERY.md) | 4 | 4 |
| 07 * | Does a completed SecureNow result qualify for reuse if the diff is empty but its earlier inventory snapshot is stale? | [FND076](https://github.com/joefrancisGA/ArchLucid/blob/0561ef48a609b526a9e36251fdf060d6b23cebcc/docs/library/FND076_DEPENDENCY_AWARE_ANALYSIS_REUSE.md) | 1 | 1 |
| 08 | If inputs change before sealing, does replacing an inactive checkpoint reset how many retries and how much time we have left? | [FND076](https://github.com/joefrancisGA/ArchLucid/blob/0561ef48a609b526a9e36251fdf060d6b23cebcc/docs/library/FND076_DEPENDENCY_AWARE_ANALYSIS_REUSE.md) | 2 | 2 |
| 09 | Does v2 reuse assume two distinct upstream outputs are equivalent when their meaning seems similar? | [FND076](https://github.com/joefrancisGA/ArchLucid/blob/0561ef48a609b526a9e36251fdf060d6b23cebcc/docs/library/FND076_DEPENDENCY_AWARE_ANALYSIS_REUSE.md) | 1 | 1 |
| 10 * | Can an empty findings list alone justify saying the scan found no problems? | [FND077](https://github.com/joefrancisGA/ArchLucid/blob/0561ef48a609b526a9e36251fdf060d6b23cebcc/docs/library/FND077_ANALYSIS_COVERAGE_HONESTY.md) | 1 | 1 |
| 11 | What is the coverage status of an old SecureNow capture without a verified receipt if it has some positive findings? | [FND077](https://github.com/joefrancisGA/ArchLucid/blob/0561ef48a609b526a9e36251fdf060d6b23cebcc/docs/library/FND077_ANALYSIS_COVERAGE_HONESTY.md) | 3 | 4 |
| 12 | Do errors in safety-critical Authority finding engines allow decisioning or direct finalization? | [FND077](https://github.com/joefrancisGA/ArchLucid/blob/0561ef48a609b526a9e36251fdf060d6b23cebcc/docs/library/FND077_ANALYSIS_COVERAGE_HONESTY.md) | 1 | 1 |
| 13 * | Can the outbound process send the marketplace activation again after a durable reservation? | [FND065](https://github.com/joefrancisGA/ArchLucid/blob/0561ef48a609b526a9e36251fdf060d6b23cebcc/docs/library/FND065_OUTBOUND_RESILIENCE_ADOPTION.md) | 1 | 2 |
| 14 | If a vendor SDK ignores cancellation, can collection that finished after the deadline still be ingested? | [FND065](https://github.com/joefrancisGA/ArchLucid/blob/0561ef48a609b526a9e36251fdf060d6b23cebcc/docs/library/FND065_OUTBOUND_RESILIENCE_ADOPTION.md) | 3 | 2 |
| 15 | Can we count mocked vendor responses as proof of real delivery to the integration? | [FND065](https://github.com/joefrancisGA/ArchLucid/blob/0561ef48a609b526a9e36251fdf060d6b23cebcc/docs/library/FND065_OUTBOUND_RESILIENCE_ADOPTION.md) | 1 | 2 |
| 16 * | What does the dedup classifier conclude if findings come from mismatched projects or have unverifiable provenance? | [FND066](https://github.com/joefrancisGA/ArchLucid/blob/0561ef48a609b526a9e36251fdf060d6b23cebcc/docs/library/FND066_EVIDENCE_BOUND_FINDING_DEDUPLICATION.md) | 5 | 3 |
| 17 | Can the pair classifier transfer a review decision from one original finding to the other? | [FND066](https://github.com/joefrancisGA/ArchLucid/blob/0561ef48a609b526a9e36251fdf060d6b23cebcc/docs/library/FND066_EVIDENCE_BOUND_FINDING_DEDUPLICATION.md) | 3 | 3 |
| 18 | Does the first deduplication component invoke a model or just accept a proposal supplied by its caller? | [FND066](https://github.com/joefrancisGA/ArchLucid/blob/0561ef48a609b526a9e36251fdf060d6b23cebcc/docs/library/FND066_EVIDENCE_BOUND_FINDING_DEDUPLICATION.md) | 1 | 1 |
| 19 | When a source document did not change but the indexing strategy changed, how do old chunk IDs get removed? | [RAG_QUALITY](https://github.com/joefrancisGA/ArchLucid/blob/0561ef48a609b526a9e36251fdf060d6b23cebcc/docs/library/RAG_QUALITY_TECHNICAL_BACKLOG.md) | — | 1 |
| 20 | Do we retrieve Azure SKU list pricing with semantic embedding search or with a lookup using meter and region? | [RAG_QUALITY](https://github.com/joefrancisGA/ArchLucid/blob/0561ef48a609b526a9e36251fdf060d6b23cebcc/docs/library/RAG_QUALITY_TECHNICAL_BACKLOG.md) | 3 | 1 |
| 21 | Are retrieved chunks automatically part of the manifest's canonical fingerprint? | [RAG_QUALITY](https://github.com/joefrancisGA/ArchLucid/blob/0561ef48a609b526a9e36251fdf060d6b23cebcc/docs/library/RAG_QUALITY_TECHNICAL_BACKLOG.md) | — | — |
| 22 | What needs to remain above its floor for how long before promoting advanced retrieval, and what artifact goes to signoff? | [PROMOTION](https://github.com/joefrancisGA/ArchLucid/blob/0561ef48a609b526a9e36251fdf060d6b23cebcc/docs/library/QUALITY_GATE_PROMOTION_PLAN.md) | — | — |
| 23 | Can the production deployment be blocked by the outstanding commercial check for a reference customer? | [PROMOTION](https://github.com/joefrancisGA/ArchLucid/blob/0561ef48a609b526a9e36251fdf060d6b23cebcc/docs/library/QUALITY_GATE_PROMOTION_PLAN.md) | — | — |
| 24 | What triggers promotion of the retrieval IR harness from warnings to a blocking check? | [PROMOTION](https://github.com/joefrancisGA/ArchLucid/blob/0561ef48a609b526a9e36251fdf060d6b23cebcc/docs/library/QUALITY_GATE_PROMOTION_PLAN.md) | 1 | 6 |
| 25 | Should the second proof run use a different uploaded architecture or isolate the effect of switching the security policy pack? | [REAL_RUNS](https://github.com/joefrancisGA/ArchLucid/blob/0561ef48a609b526a9e36251fdf060d6b23cebcc/docs/runbooks/THREE_REAL_MODE_PROOF_RUNS.md) | — | 4 |
| 26 | What do you poll for after the proof-run create request returns HTTP 202? | [REAL_RUNS](https://github.com/joefrancisGA/ArchLucid/blob/0561ef48a609b526a9e36251fdf060d6b23cebcc/docs/runbooks/THREE_REAL_MODE_PROOF_RUNS.md) | — | 6 |
| 27 * | Are three apparently qualified local records enough to certify the pilot evidence gate? | [REAL_RUNS](https://github.com/joefrancisGA/ArchLucid/blob/0561ef48a609b526a9e36251fdf060d6b23cebcc/docs/runbooks/THREE_REAL_MODE_PROOF_RUNS.md) | — | 10 |
| 28 | How does the pinned Stryker CLI treat timed-out mutants versus invalid mutants in the official score? | [MUTATION](https://github.com/joefrancisGA/ArchLucid/blob/0561ef48a609b526a9e36251fdf060d6b23cebcc/docs/library/MUTATION_TESTING_STRYKER.md) | 2 | 1 |
| 29 | Does the Stryker reporting include an equivalent-mutant status so we can count them? | [MUTATION](https://github.com/joefrancisGA/ArchLucid/blob/0561ef48a609b526a9e36251fdf060d6b23cebcc/docs/library/MUTATION_TESTING_STRYKER.md) | 1 | 5 |
| 30 | Is an empty per-PR differential mutation run scored or treated as no measurement? | [MUTATION](https://github.com/joefrancisGA/ArchLucid/blob/0561ef48a609b526a9e36251fdf060d6b23cebcc/docs/library/MUTATION_TESTING_STRYKER.md) | 2 | 1 |
| 31 | Can the planner claim a global optimum after it times out and returns the best portfolio found so far? | [OPTIMIZATION](https://github.com/joefrancisGA/ArchLucid/blob/0561ef48a609b526a9e36251fdf060d6b23cebcc/docs/architecture/REMEDIATION_PORTFOLIO_OPTIMIZATION.md) | 4 | 3 |
| 32 * | Does simulation or plan approval prove a real remediation happened? | [OPTIMIZATION](https://github.com/joefrancisGA/ArchLucid/blob/0561ef48a609b526a9e36251fdf060d6b23cebcc/docs/architecture/REMEDIATION_PORTFOLIO_OPTIMIZATION.md) | 1 | 1 |
| 33 | What objective-value property should hold if we loosen constraints but keep the underlying portfolio model unchanged? | [OPTIMIZATION](https://github.com/joefrancisGA/ArchLucid/blob/0561ef48a609b526a9e36251fdf060d6b23cebcc/docs/architecture/REMEDIATION_PORTFOLIO_OPTIMIZATION.md) | — | 7 |
| 34 | Which API response distinguishes the saved authoritative evaluation from a recomputation using current thresholds? | [AGENT](https://github.com/joefrancisGA/ArchLucid/blob/0561ef48a609b526a9e36251fdf060d6b23cebcc/docs/library/AGENT_OUTPUT_EVALUATION.md) | — | — |
| 35 | Is embedding-based evidence scoring a replacement for the deterministic claim support metric? | [AGENT](https://github.com/joefrancisGA/ArchLucid/blob/0561ef48a609b526a9e36251fdf060d6b23cebcc/docs/library/AGENT_OUTPUT_EVALUATION.md) | 7 | 6 |
| 36 | Which four agent types can use the optional rubric model judge? | [AGENT](https://github.com/joefrancisGA/ArchLucid/blob/0561ef48a609b526a9e36251fdf060d6b23cebcc/docs/library/AGENT_OUTPUT_EVALUATION.md) | 1 | 7 |

## Run fingerprints

| Input | SHA-256 |
| --- | --- |
| `model/model.onnx` | `6fd5d72fe4589f189f8ebc006442dbb529bb7ce38f8082112682524616046452` |
| `model/tokenizer.json` | `be50c3628f2bf5bb5e3a7f17b1f74611b2561a3a27eeab05e5aa30f411572037` |
| `runner/labels.tsv` | `8c5cd996fad6c3376791820474d613d9f449d7842ba0fd05714081dbb73082ca` |
| `runner/benchmark.py` | `2d6b2b9a1d96a6068252548345e49c0d89e8c081912b002a4101c21d02178b8e` |
| `scripts/ci/eval_retrieval_ir.py` | `0839df05c375fbca2bb879c5bbdf644162e7fddbb519cb1ea4af3701b4568192` |
| `ArchLucid.Retrieval/Chunking/StructureAwareTextChunker.cs` | `90d5e6326aac0cec915668f968e777ab4aca02d6cee5a3a2e9a0b8dde7231694` |
| `ArchLucid.Retrieval/Chunking/ITextChunker.cs` | `98515b684818479ae666532d7111f92c675866d1d9f3392296eab2b1ceca750a` |
| `ArchLucid.Retrieval/Chunking/SimpleTextChunker.cs` | `8fb7122f820ff8c2e44edfc6589d3a05971f1011095061185b1279ef7380f35b` |
