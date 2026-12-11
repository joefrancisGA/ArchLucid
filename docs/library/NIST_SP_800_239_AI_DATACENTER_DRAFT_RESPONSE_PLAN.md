> **Scope:** Contributor-response plan for H2 rank **#42** — [SP 800-239: AI data center security analysis (draft IPD)](https://csrc.nist.gov/pubs/sp/800/239/ipd) (NIST, July 2026). **ArchLucid** architecture-review buyer honesty when training or serving estates are in scope. Not legal advice and **not** an SP 800-239 conformity assessment.

# NIST SP 800-239 AI data center draft — response plan (rank #42)

**Index:** [`SECURITY_AI_PUBLICATIONS_2026_H2.md`](SECURITY_AI_PUBLICATIONS_2026_H2.md) · **Pin:** [`nist-sp-800-239-ai-datacenter-draft-pin.json`](nist-sp-800-239-ai-datacenter-draft-pin.json) · **Crosswalk:** [`NIST_SP_800_239_AI_DATACENTER_ARCHITECTURE_CROSSWALK.md`](NIST_SP_800_239_AI_DATACENTER_ARCHITECTURE_CROSSWALK.md)

**Related:** rank **#10** ENISA frontier AI era — [`ENISA_FRONTIER_AI_2026_RESPONSE_PLAN.md`](ENISA_FRONTIER_AI_2026_RESPONSE_PLAN.md) · sealed record — [`customer-facing/REVIEW_RECORD_INTEGRITY.md`](customer-facing/REVIEW_RECORD_INTEGRITY.md) · [`CANONICAL_FIRST_RUN_PATH.md`](CANONICAL_FIRST_RUN_PATH.md).

## Decision

**Do** position the **draft IPD** as analysis guidance for **AI data center and HPC** security posture when buyers include **training or serving** estates in a sealed architecture review.

**Do** keep honesty: ArchLucid packages **declared** cloud and dependency evidence — it does **not** operate or certify customer GPU data centers.

**Do not** claim **SP 800-239 compliant**, **NIST AI data-center certified**, or **continuous monitoring** of customer training clusters.

## Do not (buyer copy)

- **Do not** imply finalized SP 800-239 controls are implemented in-product while the publication remains **draft IPD**.
- **Do not** merge customer AI data-center posture with **ArchLucid SaaS** hosting attestation in one NIST sentence.
- **Do not** market architecture exports as **NIST data-center assessment** deliverables.

## Owner vs Engineering

| Work | Owner | Engineering |
| --- | --- | --- |
| Customer AI/HPC security program | Customer CISO / ML platform | Crosswalk + honesty tests |
| NIST final publication | GTM / security | Re-pin when SP 800-239 finalizes |
| Review intake for GPU/serving scope | Product | Intake honesty in crosswalk |
| Hosted platform isolation | Platform engineering | Separate claim boundary |

## Verification (this slice)

- `python3 -m unittest scripts.ci.tests.test_nist_sp_800_239_ai_datacenter_draft_honesty`
- `python3 scripts/ci/check_doc_links.py`