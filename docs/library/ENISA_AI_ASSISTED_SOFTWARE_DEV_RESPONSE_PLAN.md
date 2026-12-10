> **Scope:** Contributor-response plan for H2 rank **#27** — [ENISA technical advisory on AI-assisted software development (draft)](https://www.enisa.europa.eu/sites/default/files/2026-09/ENISA%20Technical%20Advisory-AI-assisted-software-development-draft.pdf) (September 2026). **Hosted platform** and engineering honesty. Not legal advice and **not** an ENISA conformity assessment.

# ENISA AI-assisted software development — response plan (rank #27)

**Index:** [`SECURITY_AI_PUBLICATIONS_2026_H2.md`](SECURITY_AI_PUBLICATIONS_2026_H2.md) · **Pin:** [`enisa-ai-assisted-software-dev-draft-pin.json`](enisa-ai-assisted-software-dev-draft-pin.json) · **Crosswalk:** [`ENISA_AI_ASSISTED_SOFTWARE_DEV_PLATFORM_CROSSWALK.md`](ENISA_AI_ASSISTED_SOFTWARE_DEV_PLATFORM_CROSSWALK.md)

**Related:** rank **#18** NIST SP 800-18 Rev. 2 system plans · future rank **#30** ENISA frontier code-review joint advisory (when sliced).

## Decision

**Do** pin five **draft advisory themes**: functional code from an assistant is not secure-by-design evidence; security constraints belong in the **task**, **review**, and **verification** steps.

**Do** align GTM and engineering language with [`PUBLIC_CLAIM_BOUNDARY_GUIDE.md`](PUBLIC_CLAIM_BOUNDARY_GUIDE.md) — agents may accelerate implementation work; they do not substitute sealed architecture review or deterministic SecureNow path proof.

**Do not** claim **ENISA alignment**, that ArchLucid **certifies AI-generated code**, or that hosted agents **replace** customer SDLC security gates.

## Do not (buyer copy)

- **Do not** treat a successful agent compile or unit test as proof of threat modeling or authorization design.
- **Do not** merge this draft advisory with rank **#10** frontier-AI strategy or rank **#6** SOC agent roadmap in one ENISA **compliance** sentence.
- **Do not** cite the September 2026 PDF as a final ENISA requirement set — it remains a **draft**.

## Owner vs Engineering

| Work | Owner | Engineering |
| --- | --- | --- |
| Customer SDLC and secure coding standards | Customer engineering leadership | Crosswalk + honesty tests |
| ENISA advisory updates | GTM / security | Re-pin when ENISA finalizes |
| Agent tool allowlists and eval regressions | Platform engineering | Existing ingress gates |
| Architecture review as evidence system | Product | [`REPEAT_REVIEW_LOOP.md`](REPEAT_REVIEW_LOOP.md) links in crosswalk |

## Verification (this slice)

- `python3 -m unittest scripts.ci.tests.test_enisa_ai_assisted_software_dev_honesty`
- `python3 scripts/ci/check_doc_links.py`