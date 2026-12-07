> **Scope:** Ordered follow-up slices for Critical queue items **FND-086**, **FND-108**, **FND-110**, **FND-111**, **FND-109** (remainder), and **FND-115+**. Not a merge authorization or production enablement plan.

# Critical queue — follow-up slices (items 1–6)

## 1. FND-086 — incremental equivalence (row stays open)

| Follow-up | Owner | Engineering slice | Done when |
| --- | --- | --- | --- |
| **1a. Versioned neighborhood cohort (added edge)** | Agent | `Versioned_added_relationship_uses_neighborhood_recompute_and_matches_full_oracle` | **Done** on `cursor/fnd-086-109-next-slice-7751` |
| **1b. Coalesced journal + versioned coordinator** | Agent | `Versioned_coalesced_relationship_additions_use_neighborhood_recompute_and_match_full_oracle` | **Done** — `neighborhood_recompute` + hop parity |
| **1c. Removal / whole-scope matrix** | Agent | Doc + `Relationship_added_without_cloud_resource_id_requires_whole_scope` | **Done** — [FND086_INCREMENTAL_EQUIVALENCE.md](FND086_INCREMENTAL_EQUIVALENCE.md) |
| **1d. Release cohort rehearsal** | Owner + **G-OPS-18** | Enable `EnableDependencyAwareAnalysisReuse` in isolated pilot; pin Worker equivalence TRX from [pr-securenow-restart-rehearsal](../../.github/workflows/pr-securenow-restart-rehearsal.yml) | Published run URL + SHA on release evidence; not agent-only |
| **1e. Row closure** | Owner | Close FND-086 only after **1b–1d** evidence or explicit deferral to GTM | Backlog row removed with assurance link |

## 2. FND-108 — selective historical revalidation

| Follow-up | Owner | Slice | Blocker |
| --- | --- | --- | --- |
| **2a. Defect registry + coordinator** | Done | [FND108_HOST_ADAPTER_SLICE.md](FND108_HOST_ADAPTER_SLICE.md) | — |
| **2b. Corrected-output retention** | Owner | **G-OPS-21** / **G-OPS-15** — `RetainCorrectedOutputAsync` and replay grants | No production retention authority |
| **2c. Hosted selective replay verification** | Agent after **2b** | Disposable SQL + approved recipes; `HistoricalCampaignCoordinatorTests` expanded with retention-enabled test double | Grant authority interface |
| **2d. Feature-flagged enablement** | Owner | Beyond internal operator routes; no public customer route | **G-OPS-18**-style gate |

**Next engineering pick (after G-OPS-21):** **2c**.

## 3. FND-110 — supersession framework

| Follow-up | Owner | Slice |
| --- | --- | --- |
| **3a. SQL + read API + sealed-records panel** | Done | [FND109_110_111 correction slice](FND109_110_111_CORRECTION_CHAIN_SLICE.md) |
| **3b. Live `IHistoricalCampaignAuthority` successor approval** | Agent | `HistoricalCampaignSupersessionApprovalReader` + `HistoricalProductDefectCampaignAuthority` store read | **Done** |
| **3c. Manifest / run-detail auto-bind** | Agent | Bind sealed manifest + architecture run detail without operator-pasted assessment id | **Done (contract)** — UI bind ships `assessmentId={routeRunId}` + sealed `manifestHash`; `AssessmentCorrectionSupersession.OriginalAssessmentId` documented as architecture `Run.RunId`; projection test keys on that Guid. Live SQL staging proof remains optional ops. |
| **3d. Export parity** | Agent | Align correction status export across workbench surfaces | **Done (UI)** — auto-loaded run-detail panel plus deliverables-row affordance (`RunDetailAssessmentCorrectionStatusArtifactsAffordance`) reuses panel download / `triggerAssessmentCorrectionStatusExportDownload` (no duplicate fetch; tabbed Activity deep-link with export param). |

**Next engineering pick:** finish **3c** sealed-assessment pin on run detail API/UI contract, then any remaining **3d** surface parity.

## 4. FND-111 — customer notices

| Follow-up | Owner | Slice |
| --- | --- | --- |
| **4a. Offline notice triage** | Done | `HistoricalCorrectionNoticePreview` |
| **4b. Campaign assessment hook** | Agent | `HistoricalCorrectionMaterialityAssessment` (public API; coordinator wiring deferred) | **Done** offline |
| **4c. Authorized notification infra** | Owner / platform | Delivery tracking, obligation records, tenant dedupe — **no live notices** from engineering slices |
| **4d. Materiality + adjudication gate before send** | Agent after **4b** | Block `notice-required` when `HumanAdjudicationPending` (already in preview API) |

**Next engineering pick:** **4b** (land with **5b**).

## 5. FND-109 — materiality (remainder)

| Follow-up | Owner | Slice |
| --- | --- | --- |
| **5a. Default criteria + adjudication gate** | Done | [#9841](https://github.com/joefrancisGA/ArchLucid/pull/9841) |
| **5b. Campaign-level assessment** | Agent | `HistoricalCorrectionMaterialityAssessment.Assess` — rollup + gate + notice preview | **Done** |
| **5c. Customer-specific criteria** | Owner / governance | Replace `DefaultHistoricalFindingMaterialityCriteria` via authorized config, not code default only |
| **5d. Live adjudication workflow** | Owner | Operator UI/API to clear pending findings with audit |

**Next engineering pick:** **5b** (this change set).

## 6. FND-115, FND-116, FND-118+ — conflicts and dependency completeness

| ID | Follow-up | Owner | Notes |
| --- | --- | --- | --- |
| **FND-115** | Mount unresolved contradiction report on Architecture / SecureNow workbenches | Agent (UI) | **Partial→expanded** — drift, diagrams, reviews, resource hub, and remediation-factory attack-path (when `runId` / `linkedRunId` present) mount shared report |
| **FND-116** | Cross-product conflict regression harness | Agent | **Partial** — `Fnd116CrossProductConflictHarnessTests` asserts SecureNow synthetic + Architecture merge conflicts share `unresolved_evidence_conflict` hold; remaining: sealed historical replay + mounted API/UI export scenarios |
| **FND-118** | Representative production collection + scoped-absence receipts | Owner | Synthetic closeout done — [FND118](../architecture/FND118_OPERATIONAL_DEPENDENCY_COVERAGE.md) |

**Next engineering pick:** **FND-115** UI mount (scoped panel, no new backend).

---

## Suggested order for the next agent batch

1. Merge **#9872** (or successor PR on `cursor/fnd-086-109-next-slice-7751`) with **1a–1c**, **3b**, **4b/5b**, and drift **FND-115** slice.
2. Close **3c** / **3d** remainder: sealed-assessment pin on run detail contract (auto-bind without honesty-only strip); optional artifacts-row export parity if required.
3. Pause **FND-108** execution until **G-OPS-21** answers **2b**.
4. **FND-086 1d–1e** and **FND-115** remainder — owner / G-OPS-18 and hub `runId` deep links from resource hub.

## GTM gates (not engineering batches)

| Backlog | Role |
| --- | --- |
| **G-OPS-18** | Isolated incremental reuse / FND-086 **1d** |
| **G-OPS-21** | Historical retention — **FND-108** **2b**, FND-096 remainder |
| **G-OPS-22** | ENUM001 promotion |
| **G-OPS-02** | Process restart proof |
| **G-OPS-15** | Related retention / enablement |