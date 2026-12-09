> **Scope:** Contributor-reference for product, content, and GTM owners. Response to rank **#6** in the June–December 2026 publication review. It is not an ENISA conformity assessment, not a SOC automation certification, and not runtime agent security monitoring.

# ENISA — agentic AI in cyber security operations (draft) — response plan

**Status:** Phase pin + SecureNow architecture-evidence crosswalk; **no** ENISA checklist automation in product.

**Ranked source:** [`SECURITY_AI_PUBLICATIONS_2026_H2.md`](SECURITY_AI_PUBLICATIONS_2026_H2.md), rank 6, score 88.

**Publication:** [Report on agentic AI in cyber security operations (draft)](https://www.enisa.europa.eu/sites/default/files/2026-11/Report%20on%20the%20Current%20State%20of%20Agentic%20Ai%20in%20Cyber%20Security%20Operations_DRAFT.pdf) (ENISA, November 2026, v2.1.0 draft). ENISA defines a **seven-step deployment roadmap** (research through decommission) with **security decision points** and risk areas at trust boundaries (user→agent, agent→runtime, agent→agent, agent→external).

## Decision

**Do** pin the seven phase names in [`enisa-agentic-cyber-ops-seven-phase-pin.json`](enisa-agentic-cyber-ops-seven-phase-pin.json) and publish a **SecureNow architecture-evidence crosswalk** — [`ENISA_AGENTIC_CYBER_OPS_SECURENOW_CROSSWALK.md`](ENISA_AGENTIC_CYBER_OPS_SECURENOW_CROSSWALK.md).

**Do** position SecureNow **AI agent exposure** (FND-185–191) as evidence for **identity, permission, and reach** questions ENISA asks in phases **02**, **03**, **05**, and **06** — on a **committed inventory snapshot**, with cited `PathId` rows.

**Do not** claim ENISA roadmap **completion**, agent **runtime** approval gates, adversarial **testing** (phase 04), or **decommission** verification (phase 07) from ArchLucid alone. **Do not** substitute pack posture for ENISA’s operational SOC agent checklist.

## Why this shape

ENISA targets **cybersecurity operations teams** deploying **their own** agents. SecureNow answers a narrower question: *given Reader-visible Azure configuration, what identities may this AI workload use and what may they reach?* That supports ENISA’s evidence requests at design and deploy gates without operating the agent or running purple-team tests.

## Alternatives set aside

| Alternative | Why set aside |
| --- | --- |
| Implement all Annex C catalogue controls in-product | Requires ENISA spreadsheet + runtime telemetry ArchLucid does not collect |
| Auto-advance ENISA phase status on each review run | Would imply operational gate approval without customer workflow |
| Merge with rank #10 ENISA frontier-AI view | Different buyer question (triage culture vs SOC agent lifecycle) |
| Replace agentic pack (AI-06) with ENISA IDs | Pack stays OWASP/ATLAS/NIST thematic; ENISA crosswalk is procurement metadata |

## Work sequence

| Step | When | Do | Done when |
| --- | --- | --- | --- |
| 1 | This change | Phase pin JSON, response plan, SecureNow crosswalk; CI honesty test; H2 index link | Tests pass |
| 2 | FND-187 demo | Show cited paths for tagged AI workloads on synthetic snapshot | FND plan acceptance criteria |
| 3 | Final ENISA report | Re-pin phase labels if v2.1.0 final changes section 2.6 | Owner review of draft→final delta |
| 4 | GTM | Procurement answer: “Snapshot architecture evidence for agent identity/reach; customer owns ENISA phase gates and SOC testing.” | No product label implying ENISA SOC agent conformity |

## Owner vs Cursor

| Work | Owner | Cursor / engineering |
| --- | --- | --- |
| SOC agent deployment decisions | Customer CISO / SOC | Crosswalk doc only |
| ENISA draft → final tracking | Security / GTM | Update pin JSON when final publishes |
| Azure AI path evidence | Engineering | FND-185–191 per existing plan |
| Agentic pack content | Content backlog | AI-06 / future AI-01 — separate from ENISA pin |
| Purple-team / phase-04 testing | Customer | Not in ArchLucid scope |

## Security, scalability, reliability, and cost

**Security:** Avoids implying runtime agent control from static inventory.

**Scalability:** Seven-phase JSON pin is stable metadata; no per-tenant ENISA sync.

**Reliability:** No new post-materialize dependency.

**Cost:** Documentation and unit test only in this slice.

## Verification

- [`../../scripts/ci/tests/test_enisa_agentic_cyber_ops_honesty.py`](../../scripts/ci/tests/test_enisa_agentic_cyber_ops_honesty.py)