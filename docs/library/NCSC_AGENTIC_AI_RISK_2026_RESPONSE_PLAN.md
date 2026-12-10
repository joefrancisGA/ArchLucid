> **Scope:** Contributor-reference for product, content, and GTM owners. Response to rank **#17** in the June–December 2026 publication review. It is not UK government or NCSC attestation, and not proof that hosted agents are sandboxed like NCSC’s operational examples.

# UK NCSC — Managing the cyber risk of agentic AI (response plan)

**Status:** Thematic crosswalk and procurement language only; no new runtime sandbox product in this slice.

**Ranked source:** [`SECURITY_AI_PUBLICATIONS_2026_H2.md`](SECURITY_AI_PUBLICATIONS_2026_H2.md), rank 17, score 80.

**Publication:** [Managing the cyber risk of agentic AI](https://www.ncsc.gov.uk/sites/default/files/2026-08/Managing-the-cyber-risk-of-agentic-AI_0.pdf) (UK NCSC, August 2026). Interim UK advice: scale controls to autonomy, sandbox agents where appropriate, keep humans accountable, and avoid prompt-only defenses for material workflows.

**Index:** [`ncsc-agentic-ai-risk-2026-pin.json`](ncsc-agentic-ai-risk-2026-pin.json) · **Crosswalk:** [`NCSC_AGENTIC_AI_RISK_2026_PRODUCT_CROSSWALK.md`](NCSC_AGENTIC_AI_RISK_2026_PRODUCT_CROSSWALK.md)

**Related:** rank **#3** [`OWASP_LLM_TOP10_2026_RESPONSE_PLAN.md`](OWASP_LLM_TOP10_2026_RESPONSE_PLAN.md) (prompt injection and agency gates) · rank **#29** NCSC *Thinking carefully before adopting agentic AI* (June 2026 adoption checklist — complementary, not duplicated here).

## Decision

ArchLucid **does not** certify workloads against NCSC agentic guidance, **does not** operate customer agent sandboxes, and **does not** replace a named human owner for customer systems.

**Do** map NCSC themes to **existing** artifacts: shipped **agentic-ai-mcp** pack posture questions, platform ingress honesty (**M-115 / M-148**), human assertions on findings, and SecureNow path explanations for privilege and exposure.

**Do** point UK buyers at honest limits in [`PUBLIC_CLAIM_BOUNDARY_GUIDE.md`](PUBLIC_CLAIM_BOUNDARY_GUIDE.md) when they ask whether ArchLucid “implements NCSC agentic AI guidance.”

## Why this shape

NCSC’s interim paper is program and design guidance — not a control ID matrix. ArchLucid’s fit is **evidence and bounded platform gates**, matching how we handled OWASP and ENISA rank #10 without claiming conformity. A dedicated NCSC pack is **deferred** until buyer RFPs cite NCSC agentic rows more often than OWASP + agentic pack themes already cover.

## Alternatives set aside

| Alternative | Why set aside |
| --- | --- |
| Ship `ncsc-agentic-ai` policy pack with NCSC paragraph citations | Needs official excerpt governance; overlap with AI-06 / agentic-ai-mcp |
| Market PF-style “NCSC agentic guidance” conformity claims | Organizational attestation language, not architecture-review product copy |
| Build customer code-execution sandboxes in-platform | Runtime containment is customer or hyperscaler scope in V1 posture |
| Merge rank #17 with ENISA rank #6 SOC agent roadmap | Different publications and buyer questions — keep cross-links only |

## Work sequence

| Step | When | Do | Done when |
| --- | --- | --- | --- |
| 1 | This change | Publish pin, plan, product crosswalk; link H2 index | Honesty test green; crosswalk cites only shipped slugs |
| 2 | Platform | Keep ingress/eval regressions aligned with rank #3 plan | No new NCSC-specific runtime without ADR |
| 3 | Content | When AI-06 pack expands sandbox themes per spec | Pack version bump + rollup update |
| 4 | GTM | Procurement answer: “We document agent reach on your architecture package and enforce host ingress allowlists; you own sandboxing and human ownership per NCSC.” | No NCSC attestation strings in claim boundary violations |

## Security, scalability, reliability, and cost

**Security:** Avoid implying sandbox or accountability controls are satisfied by static review alone.

**Scalability:** Documentation slice; no per-tenant NCSC scoring job.

**Reliability:** Manifest and platform gates remain source of truth.

**Cost:** Owner/GTM prose only; NCSC adoption workshops remain customer cost.

## Verification (this slice)

- `python3 -m unittest scripts.ci.tests.test_ncsc_agentic_ai_risk_2026_honesty`
- `python3 scripts/ci/check_doc_links.py`