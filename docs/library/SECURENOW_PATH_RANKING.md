> **Scope:** Contributor-reference — SecureNow path ranking dimensions, weights, and API surfaces. Internal engineering only.

# SecureNow path ranking (SA-09)

Rule version: **`SA09-rank-v1`**

Path ranking helps operators sort `SecurityEvidencePath` rows like an architect — not like CVSS. There is **no** multiplicative magic score and **no** percentage confidence.

## Dimensions (each capped at 4.0)

| Dimension | What it measures | Cap |
|-----------|------------------|-----|
| **Technical exposure** | Public exposure, unrestricted egress, path-kind signals | 4.0 |
| **Privilege depth** | Read/write/role/identity hops along the path | 4.0 |
| **Blast radius** | Shared-control fan-out, distinct downstream resources | 4.0 |
| **Business consequence** | Crown-jewel assertion linkage when present; otherwise **Unknown** | 4.0 |
| **Confidence band** | Path confidence band (Confirmed strongest) | 4.0 |

Stored scores use decimals with two fractional digits. **`RankOrder`** is 1-based within a snapshot (1 = highest composite sort).

## Sort policy

Default policy is a **weighted sum** of dimension scores:

| Dimension | Default weight |
|-----------|----------------|
| Technical exposure | 0.25 |
| Privilege depth | 0.20 |
| Blast radius | 0.20 |
| Business consequence | 0.15 |
| Confidence band | 0.20 |

Tie-breakers (after composite sort score): technical exposure desc, confidence band desc, `PathId` asc.

### Unknown business consequence

When `CrownJewelAssertionId` is absent, **`BusinessConsequenceScore` is stored as null** (Unknown).

The composite sort key uses a **neutral 2.0** for that dimension — neither zero nor maximum — so a catastrophic technical path is **not** demoted solely because PHI/crown-jewel classification is missing.

When an assertion is linked (SA-18), the stored consequence score reflects that linkage only while the assertion remains **Active** and unexpired. Expired or revoked assertions revert to Unknown.

### Defender posture (IE-02 companion)

When `defender-summary.json` materializes for the snapshot subscription, the ranking engine loads the ordinal posture band (`Low` / `Medium` / `High`) and applies a **blast-radius dimension adjustment** only:

| Ordinal band | Blast-radius adjustment |
|--------------|-------------------------|
| Low | +0.50 |
| Medium | +0.25 |
| High | +0.00 |
| Unknown / missing companion | +0.00 |

Breakdown `source` strings include `defender-posture-low|medium|high` when present. Numeric secure scores never appear in rank prose or API buyer fields.

Rank detail GET (`/paths/{pathId}/rank`) dimension prose includes the ordinal Defender posture band in the blast-radius paragraph when breakdown sources carry a defender token.

## Tenant-configurable weights

Tenants may persist custom weights in `SecurityEvidencePathRankWeights` (JSON map of dimension name → weight). The ranking engine reads these during post-materialize. LLM output must **not** write rank rows.

## APIs

- `GET /v1/operational-security/paths/ranked` — paged ranked paths for the scope (optional `snapshotId` filter)
- `GET /v1/operational-security/paths/{pathId}/rank` — dimension breakdown with deterministic prose

## Relation to IE-15

IE-15 remediation prioritization remains **finding-level** and is not replaced. Path ranks are independent persisted rows for SecureNow architect workflows (SA-10 cut points, SA-11 metrics).

### CISA BOD 26-04 correspondence (June 2026)

Rank **#2** in **[`SECURITY_AI_PUBLICATIONS_2026_H2.md`](SECURITY_AI_PUBLICATIONS_2026_H2.md)**. BOD 26-04 orders **security updates** by exposure, known exploitation, exploit automation, and technical impact. **`SA09-rank-v1` does not do that.** It sorts **architecture evidence paths** on a snapshot using the five dimensions in the table above. There is no vulnerability CVE row, no KEV membership, and no “exploit automation” signal in the path rank calculator.

| BOD 26-04 factor | Path rank (`SA09-rank-v1`) | Honest limit |
| --- | --- | --- |
| Exposure | **Technical exposure** (public exposure, unrestricted egress, path-kind signals) | Path topology on the snapshot — not the same as BOD internet exposure on a CVE |
| Known exploitation | — | **Unmapped** at path rank |
| Exploit automation | — | **Unmapped** |
| Technical impact | Partial analogy only: **privilege depth**, **blast radius**, **business consequence** | Independent dimensions with neutral handling for unknown consequence — **not** BOD technical impact |

Finding-level prioritization that can consume a **supplied** known-exploitation flag lives in IE-15 — see **[`REMEDIATION_PRIORITIZATION_AND_WAVES.md`](REMEDIATION_PRIORITIZATION_AND_WAVES.md)**. Federal buyers may mention BOD 26-04 in procurement; Safe wording: path rank explains **dangerous reach and privilege on the inventory you captured**; remediation priority uses **your finding fields and metadata**; neither is a BOD compliance engine.

**Verify on a later snapshot:** BOD implementation guidance (rank **#9**, [`CISA_BOD_26_04_IMPLEMENTATION_RESPONSE_PLAN.md`](CISA_BOD_26_04_IMPLEMENTATION_RESPONSE_PLAN.md)) says triage and monitoring matter because a patch alone does not prove evicted access. SecureNow treats **verify** as a **later snapshot** comparison, not proof from the remediation action itself — **[`SECURENOW_ARCHITECT_PLANE.md`](SECURENOW_ARCHITECT_PLANE.md)** · crosswalk [`CISA_BOD_26_04_SECURENOW_VERIFY_CROSSWALK.md`](CISA_BOD_26_04_SECURENOW_VERIFY_CROSSWALK.md).

### MITRE ATT&CK v20 correspondence (October 2026)

Rank **#5** in **[`SECURITY_AI_PUBLICATIONS_2026_H2.md`](SECURITY_AI_PUBLICATIONS_2026_H2.md)**. ATT&CK v20 adds Enterprise techniques for **direct and indirect prompt injection**, **AI-enabled exfiltration**, **AI result poisoning**, and **impairing autonomous defenses**. **`SA09-rank-v1` does not assign technique IDs**, sort by tactic, or imply detection-strategy coverage.

| ATT&CK v20 theme | Path rank (`SA09-rank-v1`) | Honest limit |
| --- | --- | --- |
| Prompt injection (T1698 / T1699) | — | **Unmapped** at path rank; optional **reviewer narrative** only with cited path + assertion or supplied metadata (future) |
| AI-enabled exfiltration (T1700) | Partial analogy: **technical exposure**, **privilege depth**, **capability-to-flow** paths | **May reach** topology — not observed exfiltration and not T1700 auto-labeling |
| AI result poisoning (T1608.007) | Partial analogy: **privilege** paths to retrieval/write roles | Proves **who may modify** stores — not poisoned model output |
| Impair autonomous defenses (T1685.007) | — | **Unmapped** — SOC tooling architecture is pack/reviewer scope, not rank dimensions |

Pinned IDs for procurement and pack authors: [`mitre-attack-v20-ai-technique-pin.json`](mitre-attack-v20-ai-technique-pin.json). Thematic crosswalk: [`MITRE_ATTACK_V20_PATH_TECHNIQUE_CROSSWALK.md`](MITRE_ATTACK_V20_PATH_TECHNIQUE_CROSSWALK.md). Plan: [`MITRE_ATTACK_V20_RESPONSE_PLAN.md`](MITRE_ATTACK_V20_RESPONSE_PLAN.md).

**Findings still need a cited path:** operational findings cite `PathId`; ATT&CK names belong in explainable narrative, not in composite sort scores or LLM-invented hop rows.

### CISA agentic offensive frameworks alert (November 2026)

Rank **#19** in **[`SECURITY_AI_PUBLICATIONS_2026_H2.md`](SECURITY_AI_PUBLICATIONS_2026_H2.md)**. CISA alerts that **agentic offensive frameworks** are in operational use. **`SA09-rank-v1` does not detect those frameworks**, block autonomous intrusion, or ingest offensive-tool IOCs.

| Alert theme | Path rank (`SA09-rank-v1`) | Honest limit |
| --- | --- | --- |
| Frameworks in operational use | — | **Unmapped** — procurement context only |
| Exposure and privilege on targets | **Technical exposure**, **privilege depth**, **capability-to-flow** | May-reach on captured snapshot — not live attacker tooling |
| No runtime framework detection | — | **Unmapped** — customer SOC/EDR scope |
| Cited path before findings | Inspect + rank explain cited `PathId` | Alert mention alone does not mint a finding |
| Machine-speed triage | Same composite sort as other paths | **Not** a CISA alert engine or new scanner |

Pin and crosswalk: [`CISA_AGENTIC_OFFENSIVE_FRAMEWORKS_RESPONSE_PLAN.md`](CISA_AGENTIC_OFFENSIVE_FRAMEWORKS_RESPONSE_PLAN.md) · [`CISA_AGENTIC_OFFENSIVE_FRAMEWORKS_SECURENOW_CROSSWALK.md`](CISA_AGENTIC_OFFENSIVE_FRAMEWORKS_SECURENOW_CROSSWALK.md).

### Anthropic misuse report correspondence (September 2026)

Rank **#20** in **[`SECURITY_AI_PUBLICATIONS_2026_H2.md`](SECURITY_AI_PUBLICATIONS_2026_H2.md)**. Anthropic’s report describes **vendor-side disruption** of abuse on their platform, including cyber-operation style misuse. **`SA09-rank-v1` does not detect misuse**, attribute threat actors, or replicate provider abuse programs.

| Report theme | Path rank (`SA09-rank-v1`) | Honest limit |
| --- | --- | --- |
| Vendor disruption narrative | — | **Unmapped** — provider action is out of band |
| Residual hosted-model risk | Partial analogy: **technical exposure**, **privilege depth**, paths to AI endpoints | Explains **reach on the snapshot** — not model-output safety |
| Cyber operations misuse | Partial analogy: exposure/privilege/capability-to-flow | **May reach** risky integrations — not campaign attribution |
| Architecture evidence vs. TI feed | **Deterministic rank** on committed inventory | Not an Anthropic threat-intelligence subscription |
| OWASP / ATT&CK slices (rank **#3** / **#5**) | Separate pins and crosswalks | **Do not** merge into “Anthropic validated” rank prose |

Plan: [`ANTHROPIC_MISUSE_SEPT2026_RESPONSE_PLAN.md`](ANTHROPIC_MISUSE_SEPT2026_RESPONSE_PLAN.md). Product crosswalk: [`ANTHROPIC_MISUSE_SEPT2026_PRODUCT_CROSSWALK.md`](ANTHROPIC_MISUSE_SEPT2026_PRODUCT_CROSSWALK.md). Pin: [`anthropic-misuse-sept2026-theme-pin.json`](anthropic-misuse-sept2026-theme-pin.json).

**Safe wording:** path rank supports **honest residual-risk** conversations about **who can reach hosted AI resources on the inventory you captured**; it is not proof that misuse was prevented or detected.

### EU AI cyber action plan correspondence (COM 2026/577)

Rank **#21** in **[`SECURITY_AI_PUBLICATIONS_2026_H2.md`](SECURITY_AI_PUBLICATIONS_2026_H2.md)**. The Commission action plan links **advanced AI cyber risk** with **NIS2** and the **Cyber Resilience Act**. **`SA09-rank-v1` is not a regulatory conformity engine** and does not map to NIS2 incident duties or CRA notified-body obligations.

| Action-plan theme | Path rank (`SA09-rank-v1`) | Honest limit |
| --- | --- | --- |
| NIS2 / CRA / AI policy bridge | Partial analogy: **technical exposure**, **privilege depth** on Azure AI workloads | Architecture snapshot — not legal registration |
| Safe advanced AI deployment | **Deterministic triage** on cited paths | Not EU trusted-AI certification |
| European model evaluation | — | **Unmapped** — no official EU evaluation score |
| Architecture review as policy input | Cited paths in findings | Customer-owned evidence — not a Commission filing |
| AI Act Article 50 (rank **#22**) | Separate future slice | **Do not** claim transparency compliance via COM pin |

Plan: [`EU_AI_CYBER_ACTION_PLAN_2026_RESPONSE_PLAN.md`](EU_AI_CYBER_ACTION_PLAN_2026_RESPONSE_PLAN.md). Crosswalk: [`EU_AI_CYBER_ACTION_PLAN_2026_PRODUCT_CROSSWALK.md`](EU_AI_CYBER_ACTION_PLAN_2026_PRODUCT_CROSSWALK.md). Pin: [`eu-ai-cyber-action-plan-2026-theme-pin.json`](eu-ai-cyber-action-plan-2026-theme-pin.json).

## Persistence

- `SecurityEvidencePathRanks` — one row per path per ranking pass (replaced per snapshot after path engines run)
- Recomputed in post-materialize after shared-control blast-radius engine (SA-08)
