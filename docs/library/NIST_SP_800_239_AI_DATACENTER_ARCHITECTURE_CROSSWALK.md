> **Scope:** Contributor-reference architecture-review crosswalk for NIST SP 800-239 draft AI data-center analysis themes. Not legal advice.

# NIST SP 800-239 AI data center — architecture crosswalk (rank #42)

**Pin:** [`nist-sp-800-239-ai-datacenter-draft-pin.json`](nist-sp-800-239-ai-datacenter-draft-pin.json) · **Plan:** [`NIST_SP_800_239_AI_DATACENTER_DRAFT_RESPONSE_PLAN.md`](NIST_SP_800_239_AI_DATACENTER_DRAFT_RESPONSE_PLAN.md)

| Pin theme | NIST / buyer intent (paraphrase) | ArchLucid artifact | Honest limit |
| --- | --- | --- | --- |
| `draft-ipd-not-final-baseline` | SP 800-239 remains **draft** | Pin `documentStatus: draft` | Re-pin on final publication |
| `training-serving-estate-in-scope` | Reviews may cover training/serving dependencies | [`REPEAT_REVIEW_LOOP.md`](REPEAT_REVIEW_LOOP.md) · intake — [`CANONICAL_FIRST_RUN_PATH.md`](CANONICAL_FIRST_RUN_PATH.md) | Customer-declared scope only |
| `hpc-threat-posture-context` | HPC-oriented threat and posture analysis | Policy packs + manifest evidence for cited Azure resources | No GPU telemetry or DC walkthrough |
| `separate-from-archlucid-hosted-saas` | Product-hosted review ≠ customer AI DC | [`PUBLIC_CLAIM_BOUNDARY_GUIDE.md`](PUBLIC_CLAIM_BOUNDARY_GUIDE.md) tenant isolation rows | No merged hosting + customer DC cert |
| `evidence-not-nist-datacenter-cert` | National analysis — not vendor certification | Sealed exports per [`customer-facing/REVIEW_RECORD_INTEGRITY.md`](customer-facing/REVIEW_RECORD_INTEGRITY.md) | Not SP 800-239 assessment output |

## Suggested procurement sentence

“NIST’s **SP 800-239 initial public draft** discusses **security analysis for AI data centers and HPC** — it is **not final** and **not** a product certification. ArchLucid helps teams **document and compare declared architecture evidence** when **training or serving estates** are in review scope. We **do not** certify SP 800-239 compliance, **do not** monitor customer GPU data centers, and **do not** conflate our **hosted SaaS** with your **AI data-center** security program.”