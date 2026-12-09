> **Scope:** Contributor-response plan for H2 rank **#10** — [ENISA view on cybersecurity in the frontier AI era](https://www.enisa.europa.eu/sites/default/files/2026-07/ENISA%20view%20on%20cybersecurity%20in%20the%20frontier%20AI%20era_en_0.pdf) (July 2026). **Both** product lines. Not legal advice and **not** an ENISA conformity assessment.

# ENISA frontier AI era view — response plan (rank #10)

**Index:** [`SECURITY_AI_PUBLICATIONS_2026_H2.md`](SECURITY_AI_PUBLICATIONS_2026_H2.md) · **Pin:** [`enisa-frontier-ai-2026-theme-pin.json`](enisa-frontier-ai-2026-theme-pin.json) · **Crosswalk:** [`ENISA_FRONTIER_AI_2026_PRODUCT_CROSSWALK.md`](ENISA_FRONTIER_AI_2026_PRODUCT_CROSSWALK.md)

**Related ENISA slice (rank #6):** agentic SOC operations draft — [`ENISA_AGENTIC_CYBER_OPS_RESPONSE_PLAN.md`](ENISA_AGENTIC_CYBER_OPS_RESPONSE_PLAN.md) when present on `master`.

## Decision

**Do** pin five frontier-AI **themes** (triage culture, architecture-led defense, machine-speed workflows) and publish a **product crosswalk** linking ArchLucid sealed review + SecureNow deterministic ranking.

**Do** use procurement language: ArchLucid helps teams **package and compare** architecture evidence faster; SecureNow **sorts and explains** cited paths without replacing ENISA’s operational guidance.

**Do not** claim **ENISA alignment**, **EU certification**, or that inventory capture **is** continuous machine-speed SOC operations.

## Why this shape

The July 2026 view is strategic — it does not ship a control ID matrix like AICM. The honest product fit is **workflow**: risk-based triage and architecture at the speed buyers now expect, delivered through **committed evidence** and **non-LLM ranking**, not by re-labeling scanners.

## Do not (buyer copy)

- **Do not** imply ArchLucid **replaces** ENISA recommendations or national SOC mandates.
- **Do not** merge rank #10 themes with rank #6 **seven-phase** SOC agent roadmap in a single certification sentence.
- **Do not** quote “machine speed” as proof of real-time threat blocking on the hosted platform.

## Owner vs Cursor

| Work | Owner | Cursor / engineering |
| --- | --- | --- |
| EU buyer narratives | GTM / counsel | Docs + honesty tests |
| ENISA PDF updates | Security / GTM | Re-pin if ENISA publishes v2 |
| Repeat-review evidence story | Product marketing | Link [`REPEAT_REVIEW_LOOP.md`](REPEAT_REVIEW_LOOP.md) in crosswalk |
| AI governance pack EU strings | Content | Existing pack; no new ENISA IDs |
| SOC agent runtime (rank #6) | Customer | Out of scope for rank #10 |

## Verification (this slice)

- `python3 -m unittest scripts.ci.tests.test_enisa_frontier_ai_2026_honesty`
- `python3 scripts/ci/check_doc_links.py`