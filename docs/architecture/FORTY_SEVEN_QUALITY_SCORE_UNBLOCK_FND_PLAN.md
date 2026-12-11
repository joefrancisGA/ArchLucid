> **Scope:** Engineering plan for unblocking later movement of the 47-quality architecture assessment scores. Internal only. A row does not authorize implementation, a release, a customer capture, or a score change.
> **Anchor desk:** [`../assessments/FRESH_DESK_2026_11_15_FULL_RESCORE.md`](../assessments/FRESH_DESK_2026_11_15_FULL_RESCORE.md) — SecureNow **76.66%** (9199/120), ArchLucid **79.78%** (9574/120), through score-lift round **51**.
> **Later copy:** `docs/CHANGELOG.md` score-lift rounds **52–200** (through 2026-12-02) name buyer-surface prerequisites. Each round states that `PathRankingEngine` weights are unchanged.
> **Backlog:** [`../ACTIVE_TECHNICAL_BACKLOG.md`](../ACTIVE_TECHNICAL_BACKLOG.md) **FND-208**–**FND-211**
> **Status:** Engineering **closed** 2026-12-11 (**FND-208**–**FND-211**; [closeout](../assurance/FND208_211_ENGINEERING_CLOSEOUT.md)). Not a 1.0 release blocker. Does not raise published desk scores.

# 47-quality score movement — FND plan

**Created:** 2026-12-11

The 47 qualities (total weight **120**) are the architecture assessment. Headline `(A)` is `sum(score × weight) / 120`. Score-lift rounds 52–200 made blocked exports and unsealed reviews say capture, seal, or finalize. The 2026-11-15 desk already treated that class of change as claim discipline. It did not treat it as a higher Cutting-Edge AI, AI/Agent Readiness, Time-to-Value, or Adoption Friction score.

Those four qualities, plus Marketability and Proof-of-ROI, hold most of the remaining weighted deficiency. Further prerequisite sentences do not supply the evidence the desk named.

## Order

| Order | ID | Outcome | Depends on |
| --- | --- | --- | --- |
| 1 | **FND-208** | Each of the 47 qualities, for both products, has a cap class a later desk can apply | — |
| 2 | **FND-209** | The AI substrate the desk already scored is a diffable packet | **FND-208** |
| 3 | **FND-210** | Empty receipt slots for a non-fixture SecureNow capture and a sealed ArchLucid tenant review | **FND-208** |
| 4 | **FND-211** | The review prompt stops using retrieval hit classes the faithfulness harness shows are uncited or harmful | **FND-209** |

**FND-208** through **FND-210** do not change retrieval, prompts, or model behavior. They do not raise Cutting-Edge AI Technology or AI/Agent Readiness. **FND-209** only makes a later substrate change visible. **FND-211** is that change. **FND-210** stays the owner-proof slot and does not feed the AI qualities.

## Cap classes

Use these four classes. Do not add a fifth in this band.

| Class | A later desk may raise the score when |
| --- | --- |
| `honesty-copy-exhausted` | A buyer surface gains a distinction the anchor desk had not yet scored (empty versus failure, prerequisite versus error). Another sentence on a surface already scored does not qualify. |
| `substrate` | The **FND-209** packet content hash changes because retrieval bounds, real-versus-simulator execution, structured outputs, evaluation hooks, or PilotStrict gates changed. Copy that says the weights are unchanged does not qualify. |
| `owner-proof` | The matching **FND-210** slot contains an owner receipt. A fixture walk, the labeled sample spine, or a UI line about the missing receipt does not qualify. |
| `commercial-b` | Not an `(A)` engineering target. Beta **NO_GO**, public fees, CPA-issued SOC 2, a published third-party pen test, and owner cohorts stay at weight 0 on `(A)`. |

Standing anchor judgments, until **FND-208** records the full table:

| Quality | Weight | Class | Why the anchor refused to move it on copy |
| --- | ---: | --- | --- |
| Cutting-Edge AI Technology | 8 | `substrate` | SecureNow explanation is stored paths plus Azure OpenAI or the simulator. ArchLucid is platform OpenAI, retrieval, and PilotStrict. |
| AI/Agent Readiness | 8 | `substrate` | Same substrate. SecureNow has no separate model route. ArchLucid PilotStrict is already the scored gate. |
| Time-to-Value | 7 | `owner-proof` | SecureNow value before a Reader capture is the labeled fixture. ArchLucid value before evidence and Finalize is the sample spine. |
| Marketability | 8 | `commercial-b` | Beta **NO_GO**. Public fees are out of `(A)`. |
| Adoption Friction | 6 | `owner-proof` | SecureNow still depends on Reader role and subscription scope. ArchLucid still depends on a sealed tenant run. |
| Proof-of-ROI Readiness | 5 | `owner-proof` | Sponsor ROI is labeled. A customer-verified savings study is not an engineering batch. |
| Correctness | 8 | `honesty-copy-exhausted` until re-read | Anchor credited citable refs. Re-read before any raise. Do not treat a missing buyer trail as a new ranker. |

The other 40 qualities are classified by **FND-208** from the same anchor file. Weights stay the weights in that file. Total weight stays **120**.

## Shared rules

- One ledger and two evidence packets. No new ranker, no second explanation service, and no change to `PathRankingEngine` weights.
- A row does not change a published desk score. The next `/al-light` or full desk applies the ledger.
- Owner Reader capture and owner Finalize stay on the GTM backlog. **FND-210** only reserves the slot those receipts drop into.
- Do not reopen SOC 2 CPA (**G-REAL-05**), third-party pen test (**G-ASSURANCE-02**), or GTM cohorts **M-90**, **M-44**, **M-91**, **M-92**.
- Security: a filled receipt stores a reference (scope, build SHA, capture or run id), not subscription secrets or prompt text. Tenant id is required on a filled slot. An empty slot is the default and is not a pass.
- Scalability: one JSON document beside the assessment anchor. No new service and no per-request scoring.
- Reliability: a missing packet is empty, which means the anchor scores stand. A hash mismatch fails the check.
- Cost: no model calls. Classification is a table the desk already wrote down.

## FND-208 — Cap ledger for the 47 qualities

**Question:** Which qualities can a code change still move?

**Build:** A machine-readable ledger with one row per quality per product: quality name, weight, anchor score from the 2026-11-15 full desk, cap class, and the evidence sentence copied from that desk. Cover all 47 names used in that file. Weights sum to 120 for each product.

**Reuse:** The desk tables. Do not invent a second quality model. The nine-quality model in `docs/library/ASSESSMENT_QUALITY_MODEL.md` is not this ledger.

**Done when:** A checker rejects a score-lift note that claims movement on a `substrate`, `owner-proof`, or `commercial-b` quality when the only diff is buyer copy. Honesty-copy movement remains possible only for a quality in `honesty-copy-exhausted` and only when the diff is a distinction the anchor had not scored.

## FND-209 — Scored AI substrate packet

**Question:** What substrate did the desk already score?

**Build:** One packet pinning, for SecureNow and ArchLucid, the substrate the anchor described: platform Azure OpenAI, simulator fallback, retrieval bound, PilotStrict where it applies, and the identity of `PathRankingEngine` weights (unchanged). Record a content hash.

**Reuse:** Existing execution-mode, retrieval, and PilotStrict code. Cite those files in the packet. Do not add a SecureNow-only model route to chase AI/Agent Readiness.

**Done when:** The packet hash is stable on current trunk. A test fails if the packet claims a substrate change while the hash is unchanged. Cutting-Edge AI Technology and AI/Agent Readiness are the only qualities this packet can unlock, and only after **FND-208** marks them `substrate`.

## FND-210 — Owner-proof receipt slots

**Question:** Where does a non-fixture capture or a sealed tenant review get attached?

**Build:** Two slots, both empty. The SecureNow slot accepts a reference to stored paths from a non-fixture Reader capture. The ArchLucid slot accepts a reference to a tenant run that reached capture, seal, and finalize, and is not the sample spine. Reject a fixture walk and the sample spine as fillers.

**Reuse:** Existing fixture-versus-stored and sample-versus-tenant labels. Do not run a capture. Do not finalize a customer review.

**Done when:** Empty is the committed state. Time-to-Value and Adoption Friction stay at the anchor scores while the slots are empty. Proof-of-ROI stays `owner-proof` in the ledger and does not grow a third slot in this band.

## FND-211 — Cited retrieval substrate

**Question:** Which already-shipped retrieval hits should a review prompt stop using, because the faithfulness harness shows they are uncited or harmful?

**Evidence already on trunk:** [`../quality/faithfulness-report.md`](../quality/faithfulness-report.md) (TB-595). All-on positive readiness is **0.9792**. All advanced off is **1.0000** (Δ **+0.0208**). HyDE off is **1.0000** (Δ **+0.0208**). A positive delta when a flag is disabled means those attributed hits were uncited or unhelpful. The one live Graph-RAG exemplar in [`../quality/rag-live-model-faithfulness-summary.md`](../quality/rag-live-model-faithfulness-summary.md) cites better with neighbor hits removed (**1.0** versus **0.6667**). Seventeen other live exemplars have no retrieval hits, so they do not justify a live-model spend in this row.

**Build:** Change the grounded review path, including SecureNow path explanation when it injects the same retrieval hits, so the hit classes that lose on that table are not part of the prompt a run uses. Record the winning profile on the **FND-209** packet and change its hash. Reuse `GraphRagNeighborExpander`, the HyDE and query-rewrite clients, and `scripts/ci/retrieval_ablation_profiles.py`.

**Do not build:** A new ranker. A SecureNow-only model route. Enabling community summarization (**TB-877**), iterative retrieve-critique-retry (**TB-878**), or semantic chunking (**TB-686**). Those already exist and default off. This ablation does not show a lift for turning them on. A live Azure OpenAI regression run. That stays owner-gated.

**Done when:** The profile a grounded run uses is one the TB-595 table shows is not worse than all-on on positive readiness. The **FND-209** hash changes because of that profile. Cutting-Edge AI Technology and AI/Agent Readiness are the only qualities this row can unlock. Security: the packet stores profile flags and the harness digest, not prompt text or customer evidence. Scalability: the same offline golden set, not a per-request scorer. Reliability: a profile that lowers positive readiness fails the check and stays off the run path. Cost: no new model calls. The committed harness is the measurement.
