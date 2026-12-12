> **Scope:** Contributor-response plan for H2 rank **#33** — UK NCSC [Artificial intelligence and cyber intrusion](https://www.ncsc.gov.uk/report/artificial-intelligence-and-cyber-intrusion) (November 2026). **SecureNow** exposure and path honesty. Not UK government or NCSC attestation, and **not** live intrusion or AI-offense detection.

# NCSC — AI and cyber intrusion (response plan, rank #33)

**Index:** [`SECURITY_AI_PUBLICATIONS_2026_H2.md`](SECURITY_AI_PUBLICATIONS_2026_H2.md) · **Pin:** [`ncsc-ai-cyber-intrusion-pin.json`](ncsc-ai-cyber-intrusion-pin.json) · **Crosswalk:** [`NCSC_AI_CYBER_INTRUSION_SECURENOW_CROSSWALK.md`](NCSC_AI_CYBER_INTRUSION_SECURENOW_CROSSWALK.md)

**Related:** rank **#35** NCSC offensive AI step-change statement (December 2026 — complementary board messaging) · rank **#41** *Familiar weaknesses, exploited faster* — [`NCSC_FAMILIAR_WEAKNESSES_FASTER_RESPONSE_PLAN.md`](NCSC_FAMILIAR_WEAKNESSES_FASTER_RESPONSE_PLAN.md) · rank **#17** NCSC agentic risk (August interim guidance) · path rank [`SECURENOW_PATH_RANKING.md`](SECURENOW_PATH_RANKING.md).

## Decision

**Do** treat the report as a **buyer and operator signal**: AI can **compress and scale** familiar intrusion steps — defenders still prioritize **exposure, privilege, and blast radius** on architectures they control.

**Do** map themes to **SecureNow** path inspect and **`SA09-rank-v1`** on a **captured inventory snapshot**.

**Do not** claim SecureNow provides **live AI-intrusion sensing**, **NCSC intrusion maturity scores**, or **SOC hunting** informed by NCSC reporting.

## Do not (buyer copy)

- **Do not** imply ArchLucid ingests NCSC intrusion statistics or live threat feeds from this report.
- **Do not** mint findings because a buyer cited rank **#33** without a **cited path** on the snapshot.
- **Do not** merge this report with rank **#17** agentic-management guidance as a single NCSC endorsement narrative.

## Owner vs Engineering

| Work | Owner | Engineering |
| --- | --- | --- |
| Board / SOC narrative after NCSC publications | Customer security leadership | Crosswalk + honesty tests |
| Runtime detection of AI-accelerated intrusion | Customer SOC / EDR | Document out of scope |
| Path rank and inspect UX | Product | Existing contracts |
| Procurement answers citing NCSC | GTM | Plan + suggested sentence in crosswalk |

## Verification (this slice)

- `python3 -m unittest scripts.ci.tests.test_ncsc_ai_cyber_intrusion_honesty`
- `python3 scripts/ci/check_doc_links.py`