> **Scope:** Contributor-response plan for H2 rank **#14** — [AI risk and resilience in 2026](https://cloud.google.com/security/resources/ai-risk-and-resilience-2026) (Mandiant / Google Cloud, September 2026). **ArchLucid and SecureNow** surfaces. Not legal advice and **not** a Mandiant or Google Cloud conformity assessment.

# Mandiant AI risk and resilience 2026 — response plan (rank #14)

**Index:** [`SECURITY_AI_PUBLICATIONS_2026_H2.md`](SECURITY_AI_PUBLICATIONS_2026_H2.md) · **Pin:** [`mandiant-ai-risk-resilience-2026-pin.json`](mandiant-ai-risk-resilience-2026-pin.json) · **Crosswalk:** [`MANDIANT_AI_RISK_RESILIENCE_2026_CROSSWALK.md`](MANDIANT_AI_RISK_RESILIENCE_2026_CROSSWALK.md)

**Related (rank #3):** OWASP LLM Top 10 2026 — [`OWASP_LLM_TOP10_2026_RESPONSE_PLAN.md`](OWASP_LLM_TOP10_2026_RESPONSE_PLAN.md) (platform gates and AI-01 pack path).

## Decision

**Do** pin five Mandiant-report **themes** centered on **indirect prompt injection** and **architecture intake as data**, with a crosswalk to sealed ArchLucid review and SecureNow cited-path evidence.

**Do** point buyers at [`PUBLIC_CLAIM_BOUNDARY_GUIDE.md`](PUBLIC_CLAIM_BOUNDARY_GUIDE.md) when they ask whether ArchLucid “sanitizes” customer documents or proves RAG safety.

**Do not** claim **Mandiant validation**, **Google Threat Intelligence partnership**, **live Mandiant detection**, or that inventory capture **neutralizes** indirect injection.

## Why this shape

The September 2026 Mandiant/Google report is industry threat framing — especially **poisoned retrieval context**. ArchLucid’s honest fit is **documenting intake and data flows** on a committed architecture package and keeping platform ingress gates separate from customer RAG parsers (OWASP rank #3).

## Do not (buyer copy)

- **Do not** quote Mandiant incident timelines as **product detection** or **SLA** language.
- **Do not** merge rank #14 with rank #11 GTIG tracker copy in a single “Google certified” sentence (separate pins when merged).
- **Do not** state that architecture review **blocks** indirect prompt injection in the customer’s application tier.

## Owner vs Cursor

| Work | Owner | Cursor / engineering |
| --- | --- | --- |
| Mandiant / Google procurement answers | GTM / solutions | Docs + honesty tests |
| Report updates | Security / GTM | Re-pin if Google republishes |
| OWASP platform gates (rank #3) | Engineering | Existing OWASP response plan |
| Customer RAG sanitization | Customer application teams | Out of ArchLucid scope |

## Security, scalability, reliability, and cost

**Security:** Avoids false Mandiant/Google certification and over-claiming intake sanitization.

**Scalability:** Theme pin JSON only; no threat-feed sync.

**Reliability:** No runtime dependency on Mandiant APIs.

**Cost:** Documentation and unit test in this slice.

## Verification (this slice)

- `python3 -m unittest scripts.ci.tests.test_mandiant_ai_risk_resilience_2026_honesty`
- `python3 scripts/ci/check_doc_links.py`