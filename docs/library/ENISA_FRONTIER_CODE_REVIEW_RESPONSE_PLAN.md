> **Scope:** Contributor-response plan for H2 rank **#30** — [Joint advisory on the use of frontier AI models for code review](https://www.enisa.europa.eu/publications/joint-advisory-on-the-use-of-frontier-ai-models-for-code-review) (ENISA with CERT-EU, November 2026). **ArchLucid** review honesty. Not legal advice and **not** an ENISA conformity assessment.

# ENISA frontier AI code review — response plan (rank #30)

**Index:** [`SECURITY_AI_PUBLICATIONS_2026_H2.md`](SECURITY_AI_PUBLICATIONS_2026_H2.md) · **Pin:** [`enisa-frontier-code-review-2026-pin.json`](enisa-frontier-code-review-2026-pin.json) · **Crosswalk:** [`ENISA_FRONTIER_CODE_REVIEW_ARCHITECTURE_CROSSWALK.md`](ENISA_FRONTIER_CODE_REVIEW_ARCHITECTURE_CROSSWALK.md)

**Related:** rank **#18** NIST SP 800-18 Rev. 2 system plans · rank **#10** ENISA frontier AI era view · rank **#27** ENISA AI-assisted software development (draft) when that slice is on trunk.

## Decision

**Do** explain ENISA’s experiment honestly: **frontier model code review** can surface **leads** on open-source security; it is not a substitute for **committed, cited architecture evidence**.

**Do** train GTM and reviewers: LLM-assisted narrative in ArchLucid **explains cited paths** (SA-17 posture); it does not replace the **sealed manifest** as the review record.

**Do not** claim **ENISA alignment**, that ArchLucid **automates CERT-EU-style code review**, or that a model finding **closes** a governance finding without manifest backing.

## Do not (buyer copy)

- **Do not** market “AI code review” as equivalent to the ENISA/CERT-EU experiment or its outcomes.
- **Do not** treat Chat/Ask output as a **finding** without inspect evidence and human assertion where required.
- **Do not** merge rank **#30** with SecureNow path engines as one **scanner replacement** story.

## Owner vs Engineering

| Work | Owner | Engineering |
| --- | --- | --- |
| Customer AppSec and code review programs | Customer engineering | Crosswalk + honesty tests |
| ENISA publication updates | GTM / security | Re-pin if ENISA revises advisory |
| Finding inspect and citations | Product | Existing governance UX |
| SAST/SCA tooling | Customer | Out of scope |

## Verification (this slice)

- `python3 -m unittest scripts.ci.tests.test_enisa_frontier_code_review_honesty`
- `python3 scripts/ci/check_doc_links.py`