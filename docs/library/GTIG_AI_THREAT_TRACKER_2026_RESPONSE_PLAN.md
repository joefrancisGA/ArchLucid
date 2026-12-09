> **Scope:** Contributor-response plan for H2 rank **#11** — [GTIG AI Threat Tracker: From prompting to autonomy](https://cloud.google.com/blog/topics/threat-intelligence/from-prompting-to-autonomy-the-evolution-of-adversarial-ai) (September 2026). **SecureNow** surface. Not Mandiant contract language and **not** a GTIG or Google conformity assessment.

# GTIG AI Threat Tracker 2026 — response plan (rank #11)

**Index:** [`SECURITY_AI_PUBLICATIONS_2026_H2.md`](SECURITY_AI_PUBLICATIONS_2026_H2.md) · **Pin:** [`gtig-ai-threat-tracker-2026-theme-pin.json`](gtig-ai-threat-tracker-2026-theme-pin.json) · **Crosswalk:** [`GTIG_AI_THREAT_TRACKER_SECURENOW_CROSSWALK.md`](GTIG_AI_THREAT_TRACKER_SECURENOW_CROSSWALK.md)

**Related:** OWASP LLM 2026 (rank #3) — application injection gates; this slice is **architecture path evidence** on Azure inventory.

## Decision

**Do** pin five GTIG **evolution themes** and crosswalk them to SecureNow path engines, cut points, and SA-21 honesty copy.

**Do** position SecureNow as answering: *on the inventory you captured, what identities and network paths could an agent-assisted adversary abuse?* — with cited hops and without claiming campaign timelines from GTIG stories.

**Do not** ingest GTIG feeds, imply **Mandiant detection**, or quote **hours-to-compromise** as a product SLA.

## Do not (buyer copy)

- **Do not** claim ArchLucid or SecureNow is **certified by Google Threat Intelligence**, **validated by Mandiant**, or **endorsed by GTIG**.
- **Do not** state path rank **predicts** autonomous agent attacks or **blocks** agent workflows.
- **Do not** substitute GTIG narrative for cited `PathId` evidence on findings.

## Owner vs Cursor

| Work | Owner | Cursor / engineering |
| --- | --- | --- |
| Threat-intel procurement answers | GTM / solutions | Docs + honesty tests |
| GTIG blog / tracker updates | Security / GTM | Re-pin themes if Google republishes |
| Path engine behavior | Engineering | Existing SA-01–SA-22 contracts |
| Agentic pack claims | Content | `agentic-ai-mcp` manifest themes only |

## Verification (this slice)

- `python3 -m unittest scripts.ci.tests.test_gtig_ai_threat_tracker_2026_honesty`
- `python3 scripts/ci/check_doc_links.py`