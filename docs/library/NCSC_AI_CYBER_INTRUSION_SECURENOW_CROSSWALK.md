> **Scope:** Contributor-reference thematic crosswalk from the November 2026 NCSC AI and cyber intrusion report to SecureNow contracts. Not a control matrix and not NCSC attestation.

# NCSC AI and cyber intrusion — SecureNow crosswalk (rank #33)

**Pin:** [`ncsc-ai-cyber-intrusion-pin.json`](ncsc-ai-cyber-intrusion-pin.json) · **Plan:** [`NCSC_AI_CYBER_INTRUSION_RESPONSE_PLAN.md`](NCSC_AI_CYBER_INTRUSION_RESPONSE_PLAN.md)

| Pin theme | NCSC intent (paraphrase) | ArchLucid / SecureNow artifact | Honest limit |
| --- | --- | --- | --- |
| `ai-compresses-intrusion-lifecycle` | AI can speed reconnaissance, targeting, and execution phases | Procurement context in H2 rank **#33**; architecture review records intake honesty — [`REPEAT_REVIEW_LOOP.md`](REPEAT_REVIEW_LOOP.md) | **Unmapped** to live intrusion telemetry |
| `familiar-techniques-not-new-taxonomy` | Core weaknesses remain; AI changes pace and scale | Path rank on exposure/privilege — [`SECURENOW_PATH_RANKING.md`](SECURENOW_PATH_RANKING.md); rank **#41** — [`NCSC_FAMILIAR_WEAKNESSES_FASTER_RESPONSE_PLAN.md`](NCSC_FAMILIAR_WEAKNESSES_FASTER_RESPONSE_PLAN.md) | Snapshot topology — not MITRE technique detection |
| `exposure-privilege-before-tooling-hype` | Defenders should harden reachable planes and credentials | Inspect workbench — [`SECURENOW_PATH_INSPECT_WORKBENCH.md`](SECURENOW_PATH_INSPECT_WORKBENCH.md); architect plane — [`SECURENOW_ARCHITECT_PLANE.md`](SECURENOW_ARCHITECT_PLANE.md) | **May allow / may reach** — not proof of compromise |
| `read-with-rank-35-step-change` | December statement on offensive AI step change | Cross-link in plan; rank **#35** slice owns board-level wording | Do not claim SecureNow measures “step change” |
| `no-intrusion-detection-product` | NCSC describes evolving intrusion — not a product certification | Plan scope: **does not detect** AI-driven intrusion or NCSC-classified campaigns | No IOC feed or NCSC report ingestion |

## Suggested procurement sentence

“NCSC’s November 2026 report explains how **AI can accelerate familiar intrusion paths** — it is **not** a product standard. SecureNow ranks **may-reach exposure and privilege** on **your captured Azure inventory** so operators can prioritize hardening before tooling hype. We **do not** detect AI-enabled intrusion, **do not** attest to NCSC guidance, and **do not** replace your SOC. Findings still require a **cited path** on your snapshot.”