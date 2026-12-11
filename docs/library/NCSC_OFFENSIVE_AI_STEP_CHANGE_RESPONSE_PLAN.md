> **Scope:** Contributor-response plan for H2 rank **#35** — [A major step change in AI's offensive cyber capability demands a response](https://www.ncsc.gov.uk/blogs/major-step-change-in-ais-offensive-cyber-capability-demands-response) (UK NCSC, December 2026). **SecureNow** exposure and board-level buyer honesty. Not UK government or NCSC attestation, and **not** offensive-AI detection or NCSC threat-intelligence replication.

# NCSC offensive AI step change — response plan (rank #35)

**Index:** [`SECURITY_AI_PUBLICATIONS_2026_H2.md`](SECURITY_AI_PUBLICATIONS_2026_H2.md) · **Pin:** [`ncsc-offensive-ai-step-change-pin.json`](ncsc-offensive-ai-step-change-pin.json) · **Crosswalk:** [`NCSC_OFFENSIVE_AI_STEP_CHANGE_SECURENOW_CROSSWALK.md`](NCSC_OFFENSIVE_AI_STEP_CHANGE_SECURENOW_CROSSWALK.md)

**Related:** rank **#33** NCSC AI and cyber intrusion — [`NCSC_AI_CYBER_INTRUSION_RESPONSE_PLAN.md`](NCSC_AI_CYBER_INTRUSION_RESPONSE_PLAN.md) · rank **#41** *Familiar weaknesses, exploited faster* (table — slice when authored) · rank **#17** agentic risk — [`NCSC_AGENTIC_AI_RISK_2026_RESPONSE_PLAN.md`](NCSC_AGENTIC_AI_RISK_2026_RESPONSE_PLAN.md) · rank **#29** thinking before agentic adoption — [`NCSC_THINKING_AGENTIC_AI_RESPONSE_PLAN.md`](NCSC_THINKING_AGENTIC_AI_RESPONSE_PLAN.md) · path rank [`SECURENOW_PATH_RANKING.md`](SECURENOW_PATH_RANKING.md).

## Decision

**Do** treat the blog as a **board and operator signal**: offensive use of AI has moved enough that **defensive programs** should respond — SecureNow still answers **architecture exposure** on a **captured snapshot**, not national capability indices.

**Do** map NCSC’s emphasis on **fundamentals** (reachable planes, credentials, blast radius) to existing **path rank**, inspect, and **`SA09-rank-v1`** contracts.

**Do not** claim SecureNow **detects**, **blocks**, or **scores** offensive-AI campaigns, **NCSC “step change” maturity**, or **live UK threat intelligence** from this blog.

## Do not (buyer copy)

- **Do not** imply ArchLucid or SecureNow is **NCSC certified**, **NCSC compliant**, or **endorsed** by UK government for offensive-AI defense.
- **Do not** quote the blog’s macro capability language as a **product SLA** or **hours-to-compromise** prediction on customer estates.
- **Do not** merge this blog with rank **#17** / **#29** agentic-adoption checklists as one “NCSC agentic AI approved” narrative.
- **Do not** mint findings solely because a buyer cited rank **#35** without a **cited path** on the snapshot.

## Owner vs Engineering

| Work | Owner | Engineering |
| --- | --- | --- |
| Board narrative after NCSC publications | Customer security leadership | Crosswalk + honesty tests |
| Offensive-AI sensing and SOC response | Customer SOC / national intel | Document out of scope |
| Path rank and inspect UX | Product | Existing contracts |
| Procurement answers citing NCSC | GTM | Plan + suggested sentence in crosswalk |

## Verification (this slice)

- `python3 -m unittest scripts.ci.tests.test_ncsc_offensive_ai_step_change_honesty`
- `python3 scripts/ci/check_doc_links.py`