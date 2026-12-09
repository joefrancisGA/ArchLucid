> **Scope:** Contributor-reference — remediation prioritization, wave assignment, and executive metrics (IE-15).

# Remediation prioritization and waves (IE-15)

Explainable, deterministic remediation prioritization with configurable waves and executive metrics. **No cloud apply.**

## Risk scoring

Weighted factors (persisted breakdown, GET explains the score):

- Severity, Exploitability, KnownExploitation, InternetExposure
- IdentityControlPlaneImpact, AssetCriticality, DataSensitivity, BlastRadius
- CompensatingControls (subtractive when active exception exists)
- RemediationComplexity, RemediationRisk

Rule version: `IE15-priority-v1`. Weights are tenant-configurable; formula is **not** LLM-backed.

### CISA BOD 26-04 correspondence (June 2026)

[CISA BOD 26-04](https://www.cisa.gov/news-events/directives/bod-26-04-prioritizing-security-updates-based-risk) tells federal civilian agencies to prioritize security updates using **exposure**, **known exploitation**, **exploit automation**, and **technical impact**. SecureNow **does not** implement that directive, score against it, or look up the Known Exploited Vulnerabilities catalog. IE-15 is explainable finding-level prioritization for **your** operational findings, not federal patch order.

| BOD 26-04 factor | IE-15 (`IE15-priority-v1`) | Honest limit |
| --- | --- | --- |
| Exposure | `InternetExposure` on the finding (`Exposure` field) | Ordinal level on the finding row — not a live internet reachability scan |
| Known exploitation | `KnownExploitation` from finding metadata keys `knownExploitation` or `known_exploitation` | **Supplied metadata only.** No KEV fetch, no CISA advisory ingest |
| Exploit automation | — | **Unmapped** — not a persisted IE-15 factor |
| Technical impact | Partial overlap via `Severity`, `BlastRadius`, `IdentityControlPlaneImpact`, `DataSensitivity` | Not BOD’s technical-impact rubric; do not label the total score “BOD-aligned” |

**Missing `knownExploitation` metadata (live v1):** when no metadata row is present, v1 records the factor source as `false` and includes it in the weighted sum. That is a **legacy default**, not proof of absence of known exploitation. The advisory shadow axis (`IE15-priority-v2-shadow`) treats absent metadata as **Missing** (no urgency point estimate). Any change to live v1 defaults or weights is blocked on owner calibration — see **[`G-ASSURANCE-08`](../go-to-market/GTM_BACKLOG.md)** and **[`FND087_RISK_RANKING_MATHEMATICS.md`](../assurance/FND087_RISK_RANKING_MATHEMATICS.md)**.

**Implementation guidance (same day):** [BOD 26-04 implementation guidance](https://www.cisa.gov/news-events/directives/bod-26-04-implementation-guidance-prioritizing-security-updates-based-risk) stresses forensic triage before patch and that **patching does not evict an actor already inside**. Remediation instances remain **advisory**; **verification** belongs on a **later inventory snapshot**, per the architect plane — not “patch applied” alone. See **[`SECURENOW_ARCHITECT_PLANE.md`](SECURENOW_ARCHITECT_PLANE.md)** (advisory remediation + verify on next snapshot).

**Path rank is separate:** architect path sort (`SA09-rank-v1`) is documented in **[`SECURENOW_PATH_RANKING.md`](SECURENOW_PATH_RANKING.md)**. Do not merge path rank with IE-15 or claim either queue is BOD 26-04.

## Waves

- Create by `targetSize` (any positive integer; defaults suggested: 1, 5, 25, 100, 500) **or** explicit `CloudResourceId` list.
- Members are ranked open findings; approved instances are auto-assigned via `AssignWaveAsync`.

## Metrics (`ReadAuthority`, tenant scoped)

Open count, risk-weighted open, critical exposure, created/remediated per week, net burn, recurrence, ExactMatch pattern coverage %, automation %, verification failures, exceptions active/expiring/expired, business-blocked, average age, top ControlId/PatternKey.

## API

- `GET /v1/operational-security/remediation-prioritization/ranked`
- `GET /v1/operational-security/remediation-prioritization/findings/{findingId}/score`
- `PUT /v1/operational-security/remediation-prioritization/weights`
- `POST /v1/operational-security/remediation-waves`
- `GET /v1/operational-security/remediation-metrics`
