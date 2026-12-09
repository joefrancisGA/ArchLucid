> **Scope:** Contributor-reference for product, content, and GTM owners. Response to rank **#5** in the June–December 2026 publication review. It is not a MITRE endorsement, not Sentinel rule coverage, and not proof that SecureNow detects ATT&CK techniques automatically.

# MITRE ATT&CK v20 — response plan

**Status:** Pinned Enterprise AI techniques + SecureNow honesty correspondence; **no** persisted technique IDs on path rank rows in this slice.

**Ranked source:** [`SECURITY_AI_PUBLICATIONS_2026_H2.md`](SECURITY_AI_PUBLICATIONS_2026_H2.md), rank 5, score 89.

**Publication:** [ATT&CK v20 updates (October 2026)](https://attack.mitre.org/resources/updates/updates-october-2026/). v20 adds Enterprise techniques for **direct and indirect prompt injection**, **AI-enabled exfiltration**, **AI result poisoning**, and **impairing autonomous defenses**, plus campaigns documenting AI-assisted breaches.

## Decision

**Do** pin the AI-relevant Enterprise technique IDs and URLs in [`mitre-attack-v20-ai-technique-pin.json`](mitre-attack-v20-ai-technique-pin.json) and publish a **thematic** path-to-technique crosswalk for reviewers and pack authors — [`MITRE_ATTACK_V20_PATH_TECHNIQUE_CROSSWALK.md`](MITRE_ATTACK_V20_PATH_TECHNIQUE_CROSSWALK.md).

**Do** document that **`SA09-rank-v1` does not assign MITRE technique IDs** and that **operational findings still require a cited `PathId`** before buyer-facing claims.

**Do not** auto-label paths with T1699–T1700 from inventory topology. **Do not** conflate ATT&CK Enterprise (threat tradecraft) with **MITRE ATLAS** (`AML.T*`) used in AI-06 / AI-14 pack mappings. **Do not** claim detection-strategy satisfaction or percentage-based tactic maturity from architecture-review paths alone.

## Why this shape

SecureNow paths are **snapshot-bound configuration evidence** (privilege, intended reachability, capability-to-flow). ATT&CK v20 AI techniques describe **adversary behavior** against LLM interfaces and AI agents. The overlap is **narrative and training**, not a second scoring engine. Persisting technique IDs belongs on **findings or human-authored narrative** after a path is cited — not on rank sort keys.

## Alternatives set aside

| Alternative | Why set aside |
| --- | --- |
| Ingest full ATT&CK STIX on every snapshot materialize | High maintenance; no Reader-only Azure signal for prompt injection attempts |
| Map path rank dimensions to ATT&CK tactics | Would imply detection maturity scores ArchLucid does not possess |
| Replace ATLAS references in agentic pack with ATT&CK T1699 | Different corpora (ML adversarial vs enterprise LLM tradecraft); keep both with clear labels |
| Wire technique IDs into IE-15 urgency | Finding prioritization stays on operational fields — see BOD correspondence honesty |

## Work sequence

| Step | When | Do | Done when |
| --- | --- | --- | --- |
| 1 | This change | Pin JSON, response plan, path crosswalk, `SECURENOW_PATH_RANKING` correspondence; CI guards | Tests pass; rank prose contains no technique IDs |
| 2 | FND-187+ buyer slice | Allow optional **`relatedAttackTechniqueIds`** on finding narrative metadata (supplied or reviewer-edited only) | Contract + migration; validator accepts only pinned IDs |
| 3 | Sentinel pack (future) | Map analytics rules to ATT&CK IDs per pack spec — separate from SecureNow paths | Pack authoring batch |
| 4 | GTM | Procurement answer: “Paths show may-reach privilege on your snapshot; ATT&CK labels are optional reviewer taxonomy, not runtime detection.” | No marketing-surface percentage derived from ATT&CK technique labels |

## Owner vs Cursor

| Work | Owner | Cursor / engineering |
| --- | --- | --- |
| Pin MITRE release version for procurement answers | Security / GTM | Maintain `mitre-attack-v20-ai-technique-pin.json` when MITRE ships v20.1+ deltas |
| SOC detection strategy mapping | Customer SOC | Document only; no ArchLucid rule authoring in this slice |
| SecureNow AI agent exposure narrative | Product | Cross-link FND-185–191 plan; cite paths before technique names |
| Optional finding metadata field | Engineering backlog | Step 2 above — not in this PR |
| Sentinel SIEM pack ATT&CK alignment | Content backlog | AI pack program — not SecureNow engine |

## Security, scalability, reliability, and cost

**Security:** Prevents false confidence that path rank substitutes for runtime SOC or EDR detection.

**Scalability:** JSON pin is O(1) maintenance for five techniques versus full STIX sync.

**Reliability:** Path and rank records unchanged; no new failure mode in post-materialize.

**Cost:** Documentation and unit tests only in this slice.

## Verification

- `python3 -m unittest scripts.ci.tests.test_mitre_attack_v20_path_honesty` (or `python3 -m unittest discover -s scripts/ci/tests -p test_mitre_attack_v20_path_honesty.py`)
- `SecurityEvidencePathRankExplanationBuilderTests` — rank prose excludes ATT&CK technique IDs