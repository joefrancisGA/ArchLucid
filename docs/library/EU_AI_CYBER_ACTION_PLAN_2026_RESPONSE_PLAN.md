> **Scope:** Contributor-response plan for H2 rank **#21** — [EU Action Plan on Cybersecurity and Artificial Intelligence, COM(2026) 577](https://eur-lex.europa.eu/legal-content/EN/TXT/?uri=celex%3A52026DC0577) (July 2026). **Both** product lines. Not legal advice and **not** a European Commission or EU conformity assessment.

# EU AI cyber action plan (COM 2026/577) — response plan (rank #21)

**Index:** [`SECURITY_AI_PUBLICATIONS_2026_H2.md`](SECURITY_AI_PUBLICATIONS_2026_H2.md) · **Pin:** [`eu-ai-cyber-action-plan-2026-theme-pin.json`](eu-ai-cyber-action-plan-2026-theme-pin.json) · **Crosswalk:** [`EU_AI_CYBER_ACTION_PLAN_2026_PRODUCT_CROSSWALK.md`](EU_AI_CYBER_ACTION_PLAN_2026_PRODUCT_CROSSWALK.md)

**Related slices:** rank **#22** [AI Act Article 50 transparency](https://digital-strategy.ec.europa.eu/en/policies/guidelines-ai-transparency-obligations) (deployer labelling — separate plan when shipped) · rank **#10** ENISA frontier AI view (EU cyber narrative).

## Decision

**Do** pin five **policy-bridge themes** (NIS2/CRA/AI, safe deployment, evaluation context) and publish a **product crosswalk** for EU/UK buyer conversations.

**Do** describe ArchLucid sealed packages as **inputs** to customer cyber-AI governance — alongside CRA/NIS2 programs the customer runs.

**Do not** claim **EU certification**, **Commission validation**, **NIS2 conformity**, or that inventory capture **files** an action-plan deliverable with Brussels.

## Do not (buyer copy)

- **Do not** merge CRA conformity language with a single “COM 577 compliant” headline.
- **Do not** promise official **EU model evaluation** results from architecture review.
- **Do not** substitute path ranking for **NIS2 incident reporting** or **CRA vulnerability handling** workflows.

## Owner vs Cursor

| Work | Owner | Cursor / engineering |
| --- | --- | --- |
| NIS2 / CRA / AI Act legal interpretation | Customer DPO / counsel | Crosswalk + honesty tests |
| Commission policy updates | GTM / security | Re-pin dates and theme labels |
| Azure architecture evidence | Product | Existing review + compare UX |
| Article 50 transparency labels | Product / legal | Rank **#22** slice when authorized |

## Verification (this slice)

- `python3 -m unittest scripts.ci.tests.test_eu_ai_cyber_action_plan_2026_honesty`
- `python3 scripts/ci/check_doc_links.py`