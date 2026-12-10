> **Scope:** Contributor-response plan for H2 rank **#29** — [Thinking carefully before adopting agentic AI](https://www.ncsc.gov.uk/sites/default/files/2026-06/Thinking-carefully-before-adopting-agentic-AI.pdf) (UK NCSC, June 2026). **Both** product lines. Not legal advice and **not** UK government or NCSC attestation.

# NCSC thinking carefully before agentic AI — response plan (rank #29)

**Index:** [`SECURITY_AI_PUBLICATIONS_2026_H2.md`](SECURITY_AI_PUBLICATIONS_2026_H2.md) · **Pin:** [`ncsc-thinking-agentic-ai-2026-pin.json`](ncsc-thinking-agentic-ai-2026-pin.json) · **Crosswalk:** [`NCSC_THINKING_AGENTIC_AI_PRODUCT_CROSSWALK.md`](NCSC_THINKING_AGENTIC_AI_PRODUCT_CROSSWALK.md)

**Related:** rank **#17** interim agentic risk paper — [`NCSC_AGENTIC_AI_RISK_2026_RESPONSE_PLAN.md`](NCSC_AGENTIC_AI_RISK_2026_RESPONSE_PLAN.md) · rank **#3** OWASP LLM Top 10 2026 · [`PUBLIC_CLAIM_BOUNDARY_GUIDE.md`](PUBLIC_CLAIM_BOUNDARY_GUIDE.md).

## Decision

**Do** pin five **pre-adoption checklist themes**: named human owner, least privilege, short-lived credentials, and incident readiness **before** agents touch production systems.

**Do** cite ETSI EN 304 223 only as **external baseline context** the NCSC PDF references — not as an ArchLucid conformity mapping.

**Do not** claim ArchLucid **certifies NCSC adoption readiness**, **assigns** customer human owners in product, or **enforces** credential TTL in customer estates.

## Do not (buyer copy)

- **Do not** imply purchasing ArchLucid satisfies NCSC’s pre-flight checklist without customer program work.
- **Do not** merge rank **#29** adoption checklist with rank **#17** interim risk guidance in one NCSC **compliance** sentence.
- **Do not** market hosted agents as NCSC-sandboxed production systems.

## Owner vs Engineering

| Work | Owner | Engineering |
| --- | --- | --- |
| Named owner and incident plan | Customer program lead | Crosswalk + honesty tests |
| Least privilege and credential policy | Customer IAM / security | SecureNow path evidence only |
| ETSI baseline procurement cites | GTM with counsel | Pin mentions external standard only |
| Platform ingress allowlists | Platform engineering | M-115 / M-148 honesty (rank #17 crosswalk) |

## Verification (this slice)

- `python3 -m unittest scripts.ci.tests.test_ncsc_thinking_agentic_ai_honesty`
- `python3 scripts/ci/check_doc_links.py`