> **Scope:** Contributor-response plan for H2 rank **#41** — [Familiar weaknesses, exploited faster](https://www.ncsc.gov.uk/blogs/familiar-weaknesses-exploited-faster-defending-against-agentic-cyber-attacks) (UK NCSC, November 2026). **SecureNow** exposure and path honesty. Not UK government or NCSC attestation, and **not** agentic-attack detection.

# NCSC familiar weaknesses, exploited faster — response plan (rank #41)

**Index:** [`SECURITY_AI_PUBLICATIONS_2026_H2.md`](SECURITY_AI_PUBLICATIONS_2026_H2.md) · **Pin:** [`ncsc-familiar-weaknesses-faster-pin.json`](ncsc-familiar-weaknesses-faster-pin.json) · **Crosswalk:** [`NCSC_FAMILIAR_WEAKNESSES_FASTER_SECURENOW_CROSSWALK.md`](NCSC_FAMILIAR_WEAKNESSES_FASTER_SECURENOW_CROSSWALK.md)

**Related:** rank **#33** NCSC AI and cyber intrusion — [`NCSC_AI_CYBER_INTRUSION_RESPONSE_PLAN.md`](NCSC_AI_CYBER_INTRUSION_RESPONSE_PLAN.md) · rank **#35** offensive AI step change — [`NCSC_OFFENSIVE_AI_STEP_CHANGE_RESPONSE_PLAN.md`](NCSC_OFFENSIVE_AI_STEP_CHANGE_RESPONSE_PLAN.md) · rank **#19** CISA agentic offensive frameworks — [`CISA_AGENTIC_OFFENSIVE_FRAMEWORKS_RESPONSE_PLAN.md`](CISA_AGENTIC_OFFENSIVE_FRAMEWORKS_RESPONSE_PLAN.md) · path rank [`SECURENOW_PATH_RANKING.md`](SECURENOW_PATH_RANKING.md).

## Decision

**Do** treat the blog as **defensive messaging**: **weaknesses stay familiar** while **agentic tooling accelerates exploitation** — SecureNow still prioritizes **exposure and privilege** on a **captured snapshot** via existing path engines.

**Do** align procurement with rank **#33** and **#35** without collapsing NCSC publications into one endorsement narrative.

**Do not** claim SecureNow **detects agentic attacks**, **blocks autonomous intrusion**, or **certifies NCSC agentic-defense readiness**.

## Do not (buyer copy)

- **Do not** imply **NCSC compliant**, **NCSC endorsed**, or **validated by NCSC** for path rank outputs.
- **Do not** market a **new scanner category** for agentic offenses — cite **`SA09-rank-v1`** honesty instead.
- **Do not** mint findings solely because a buyer cited rank **#41** without a **cited path** on the snapshot.
- **Do not** merge UK NCSC blog copy with rank **#19** CISA alerts as one transatlantic **agentic certified** claim.

## Owner vs Engineering

| Work | Owner | Engineering |
| --- | --- | --- |
| SOC detection of agentic intrusion | Customer SOC | Document out of scope |
| Exposure remediation on cloud estate | Customer engineering | Path rank + inspect UX |
| NCSC / CISA publication updates | GTM | Re-pin when NCSC republishes |
| Procurement answers | GTM | Plan + crosswalk sentence |

## Verification (this slice)

- `python3 -m unittest scripts.ci.tests.test_ncsc_familiar_weaknesses_faster_honesty`
- `python3 scripts/ci/check_doc_links.py`