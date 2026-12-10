> **Scope:** Contributor-response plan for H2 rank **#13** — [ENISA Threat Landscape 2026](https://www.enisa.europa.eu/publications/enisa-threat-landscape-2026) (September 2026). **Both** product lines. Not legal advice and **not** an ENISA conformity assessment.

# ENISA Threat Landscape 2026 — response plan (rank #13)

**Index:** [`SECURITY_AI_PUBLICATIONS_2026_H2.md`](SECURITY_AI_PUBLICATIONS_2026_H2.md) · **Pin:** [`enisa-threat-landscape-2026-pin.json`](enisa-threat-landscape-2026-pin.json) · **Crosswalk:** [`ENISA_THREAT_LANDSCAPE_2026_CROSSWALK.md`](ENISA_THREAT_LANDSCAPE_2026_CROSSWALK.md)

**Related ENISA slices:** frontier-AI view (rank #10) · agentic SOC operations draft (rank #6) — separate pins; do not merge certification language.

## Decision

**Do** pin five threat-landscape **themes** (supplier/cloud dependency blast radius, AI on the kill chain, incident-trend context) and publish a **product crosswalk** to ArchLucid sealed review and SecureNow path evidence.

**Do** use procurement language: ArchLucid helps buyers **document and compare** architecture dependencies on a committed snapshot; SecureNow **explains cited paths** through cloud and third-party edges.

**Do not** claim **ENISA alignment**, ingest ENISA’s **incident corpus**, or imply population-wide **threat prediction** from inventory ranking.

## Why this shape

The September 2026 threat landscape is a **macro trend** report (8,257 incidents in calendar 2025 in ENISA’s public narrative). The honest product fit is **dependency and path evidence** on the customer’s Azure architecture — the same questions ENISA highlights, answered on **cited inventory**, not by re-hosting ENISA statistics as product metrics.

## Alternatives set aside

| Alternative | Why set aside |
| --- | --- |
| Ship ENISA incident statistics in-product dashboards | Would imply operational threat intelligence ArchLucid does not collect |
| Auto-map every ENISA trend to a policy-pack control | Report is thematic; no stable control ID matrix like CSA AICM |
| Merge rank #13 with rank #10 frontier themes | Different publication and buyer question (annual landscape vs frontier-AI strategy) |
| Claim SecureNow “blocks” AI kill-chain stages | Ranking explains exposure; it does not prevent attacks |

## Do not (buyer copy)

- **Do not** imply ArchLucid **certifies** against ENISA Threat Landscape 2026 or **endorses** ENISA conclusions for the customer’s estate.
- **Do not** quote ENISA incident counts as **proof** that a specific tenant was attacked or will be attacked.
- **Do not** substitute threat-landscape narrative for cited `PathId` rows on findings.

## Owner vs Cursor

| Work | Owner | Cursor / engineering |
| --- | --- | --- |
| EU threat-landscape procurement narratives | GTM / counsel | Docs + honesty tests |
| ENISA annual report updates | Security / GTM | Re-pin if ENISA publishes a revised 2026 edition |
| Path and dependency evidence | Engineering | Existing SecureNow architect plane |
| MITRE AI techniques on paths | Engineering | Rank #5 ATT&CK v20 pin when merged |

## Security, scalability, reliability, and cost

**Security:** Avoids false threat-intel or ENISA conformity claims.

**Scalability:** JSON theme pin is stable metadata; no per-tenant ENISA sync.

**Reliability:** No new runtime dependency on ENISA publications.

**Cost:** Documentation and unit test only in this slice.

## Verification (this slice)

- `python3 -m unittest scripts.ci.tests.test_enisa_threat_landscape_2026_honesty`
- `python3 scripts/ci/check_doc_links.py`