> **Scope:** Contributor-response plan for H2 rank **#37** — [Commission opinion on the Code of Practice on AI-generated content](https://digital-strategy.ec.europa.eu/en/library/commission-opinion-assessment-code-practice-transparency-ai-generated-content) (European Commission / AI Board, July 2026). **ArchLucid** deployer and export honesty. Not legal advice and **not** an EU AI Act conformity assessment.

# EU Commission transparency code opinion — response plan (rank #37)

**Index:** [`SECURITY_AI_PUBLICATIONS_2026_H2.md`](SECURITY_AI_PUBLICATIONS_2026_H2.md) · **Pin:** [`eu-commission-code-practice-opinion-pin.json`](eu-commission-code-practice-opinion-pin.json) · **Crosswalk:** [`EU_COMMISSION_CODE_OPINION_ARCHITECTURE_CROSSWALK.md`](EU_COMMISSION_CODE_OPINION_ARCHITECTURE_CROSSWALK.md)

**Related:** rank **#32** voluntary code of practice — [`EU_AI_CODE_PRACTICE_TRANSPARENCY_RESPONSE_PLAN.md`](EU_AI_CODE_PRACTICE_TRANSPARENCY_RESPONSE_PLAN.md) · rank **#22** Article 50 transparency — [`EU_AI_ACT_ARTICLE_50_RESPONSE_PLAN.md`](EU_AI_ACT_ARTICLE_50_RESPONSE_PLAN.md) · rank **#28** Omnibus timeline — [`EU_AI_ACT_OMNIBUS_TIMELINE_RESPONSE_PLAN.md`](EU_AI_ACT_OMNIBUS_TIMELINE_RESPONSE_PLAN.md).

## Decision

**Do** explain the **Commission opinion** as assessing the **voluntary code** as an **adequate way** for providers to **demonstrate** Article **50** marking and labelling — while **adherence is not conclusive proof** of compliance.

**Do** keep buyer copy honest: ArchLucid **does not** issue Commission opinions, **does not** sign the code, and **does not** treat sealed exports as code-adherence or opinion-conformity certificates.

**Do not** imply that citing the opinion or using a signing provider **automatically satisfies** deployer transparency duties on customer publications.

## Do not (buyer copy)

- **Do not** claim **European Commission certified**, **AI Act compliant via code opinion**, or **validated by the Commission** for ArchLucid or customer exports.
- **Do not** state that **code adherence proves** full EU AI Act conformity without customer legal review.
- **Do not** merge the opinion with rank **#32** code text as a single “EU transparency certified” product story.
- **Do not** implement or market an in-product **marking/labelling engine** justified solely by this opinion.

## Owner vs Engineering

| Work | Owner | Engineering |
| --- | --- | --- |
| Deployer disclosure and marking on customer-facing AI content | Customer legal / comms | Crosswalk + honesty tests |
| Provider code signatories | Model vendors | Out of ArchLucid scope |
| Article 50 obligation messaging | GTM / legal | Rank **#22** remains canonical |
| Export and share-link limits | Product | Honest limits in crosswalk |

## Verification (this slice)

- `python3 -m unittest scripts.ci.tests.test_eu_commission_code_opinion_transparency_honesty`
- `python3 scripts/ci/check_doc_links.py`