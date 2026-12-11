> **Scope:** Contributor-response plan for H2 rank **#32** — [Code of Practice on Transparency of AI-generated Content](https://digital-strategy.ec.europa.eu/en/policies/code-practice-ai-generated-content) (EU AI Office, July 2026). **ArchLucid** deployer/export honesty. Not legal advice and **not** an EU AI Act conformity assessment.

# EU AI Office transparency code of practice — response plan (rank #32)

**Index:** [`SECURITY_AI_PUBLICATIONS_2026_H2.md`](SECURITY_AI_PUBLICATIONS_2026_H2.md) · **Pin:** [`eu-ai-code-practice-transparency-pin.json`](eu-ai-code-practice-transparency-pin.json) · **Crosswalk:** [`EU_AI_CODE_PRACTICE_TRANSPARENCY_ARCHITECTURE_CROSSWALK.md`](EU_AI_CODE_PRACTICE_TRANSPARENCY_ARCHITECTURE_CROSSWALK.md)

**Related:** rank **#22** Article 50 transparency — [`EU_AI_ACT_ARTICLE_50_RESPONSE_PLAN.md`](EU_AI_ACT_ARTICLE_50_RESPONSE_PLAN.md) · rank **#37** Commission opinion on the code — [`EU_COMMISSION_CODE_OPINION_TRANSPARENCY_RESPONSE_PLAN.md`](EU_COMMISSION_CODE_OPINION_TRANSPARENCY_RESPONSE_PLAN.md).

## Decision

**Do** explain the code as a **voluntary** mechanism providers may use to **demonstrate** Article **#50** marking and labelling — while **legal duties remain** whether or not anyone signs.

**Do** keep deployer copy honest: sealed review exports are **evidence**, not automatic compliance with the voluntary code or deployer disclosure UX.

**Do not** claim ArchLucid **signed** the code, **implements** marking/labelling engines, or **certifies** customers as code adherents.

## Do not (buyer copy)

- **Do not** imply signing the code is required to use ArchLucid in the EU.
- **Do not** merge voluntary code adherence with rank **#28** high-risk calendar messaging.
- **Do not** treat generated review prose as pre-labelled under Article 50 without customer policy.

## Owner vs Engineering

| Work | Owner | Engineering |
| --- | --- | --- |
| Deployer disclosure and marking policies | Customer legal / comms | Crosswalk + honesty tests |
| Provider code participation | Model vendors | Out of ArchLucid scope |
| Export and share-link copy | Product / legal | Honest limits |
| Article 50 themes | GTM | Rank **#22** slice remains canonical for obligations |

## Verification (this slice)

- `python3 -m unittest scripts.ci.tests.test_eu_ai_code_practice_transparency_honesty`
- `python3 scripts/ci/check_doc_links.py`