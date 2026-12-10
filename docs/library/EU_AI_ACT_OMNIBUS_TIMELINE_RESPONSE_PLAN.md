> **Scope:** Contributor-response plan for H2 rank **#28** — [AI Act application timeline after the AI Omnibus](https://digital-strategy.ec.europa.eu/en/policies/regulatory-framework-ai) (Commission communication, July 2026). **ArchLucid** buyer calendar honesty. Not legal advice and **not** an EU AI Act conformity assessment.

# EU AI Act Omnibus timeline — response plan (rank #28)

**Index:** [`SECURITY_AI_PUBLICATIONS_2026_H2.md`](SECURITY_AI_PUBLICATIONS_2026_H2.md) · **Pin:** [`eu-ai-act-omnibus-timeline-pin.json`](eu-ai-act-omnibus-timeline-pin.json) · **Crosswalk:** [`EU_AI_ACT_OMNIBUS_TIMELINE_ARCHITECTURE_CROSSWALK.md`](EU_AI_ACT_OMNIBUS_TIMELINE_ARCHITECTURE_CROSSWALK.md)

**Related:** rank **#22** Article 50 transparency (already effective) — [`EU_AI_ACT_ARTICLE_50_RESPONSE_PLAN.md`](EU_AI_ACT_ARTICLE_50_RESPONSE_PLAN.md) · pack depth — [`ai-pack-design-specs/SPEC_AI04_EU_AI_ACT.md`](ai-pack-design-specs/SPEC_AI04_EU_AI_ACT.md).

## Decision

**Do** pin the Commission’s **stated application dates** for Annex III high-risk rules (**2 December 2027**) and product-embedded high-risk rules (**2 August 2028**), and remind GTM that **Article 50** transparency already applies (rank **#22**).

**Do** position ArchLucid as **evidence packaging** for architecture and governance questions buyers ask while planning — not as legal classification or Notified Body readiness.

**Do not** claim **EU AI Act compliant**, **high-risk certified**, or that a sealed review **determines** Annex III scope for the buyer’s system.

## Do not (buyer copy)

- **Do not** tell customers ArchLucid **classifies** their solution as high-risk or limited-risk — classification stays with **customer counsel**.
- **Do not** merge Omnibus **calendar** messaging with Article **#50** labelling duties in one conformity sentence.
- **Do not** imply policy-pack thematic strings are a CE marking or conformity declaration.

## Owner vs Engineering

| Work | Owner | Engineering |
| --- | --- | --- |
| Legal applicability and classification | Customer counsel | Crosswalk dates only |
| Procurement urgency narratives | GTM | Pin + honesty tests |
| AI governance pack EU strings | Policy engineering | Existing pack; no new legal IDs |
| High-risk conformity programs | Customer quality / RA | Out of product scope |

## Verification (this slice)

- `python3 -m unittest scripts.ci.tests.test_eu_ai_act_omnibus_timeline_honesty`
- `python3 scripts/ci/check_doc_links.py`