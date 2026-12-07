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

**Next engineering pick:** agent slices **3c–3d** closed; row stays open for optional live SQL supersession proof only (ops).

## 4. FND-111 — customer notices

| Follow-up | Owner | Slice |
| --- | --- | --- |
| **4a. Offline notice triage** | Done | `HistoricalCorrectionNoticePreview` |
| **4b. Campaign assessment hook** | Agent | `HistoricalCorrectionMaterialityAssessment` (public API; coordinator wiring deferred) | **Done** offline |
| **4c. Authorized notification infra** | Owner / platform | Delivery tracking, obligation records, tenant dedupe — **no live notices** from engineering slices |
| **4d. Materiality + adjudication gate before send** | Agent after **4b** | Block `notice-required` when `HumanAdjudicationPending` (wired in `Preview` / `PreviewDistinct` + Python mirror + regressions) | **Done** |

**Next engineering pick:** **4c** — authorized notification infra (owner); engineering does not send live notices.

## 5. FND-109 — materiality (remainder)

| Follow-up | Owner | Slice |
| --- | --- | --- |
| **5a. Default criteria + adjudication gate** | Done | [#9841](https://github.com/joefrancisGA/ArchLucid/pull/9841) |
| **5b. Campaign-level assessment** | Agent | `HistoricalCorrectionMaterialityAssessment.Assess` — rollup + gate + notice preview | **Done** |
| **5c. Customer-specific criteria** | Owner / governance | Replace `DefaultHistoricalFindingMaterialityCriteria` via authorized config, not code default only |
| **5d. Live adjudication workflow** | Owner | Operator UI/API to clear pending findings with audit |

**Next engineering pick:** owner **5c–5d** (customer criteria + live adjudication UI); no further agent default-only work.

## 6. FND-115, FND-116, FND-118+ — conflicts and dependency completeness

| ID | Follow-up | Owner | Notes |
| --- | --- | --- | --- |
| **FND-115** | Mount unresolved contradiction report on Architecture / SecureNow workbenches | Agent (UI) | **Partial→expanded** — drift, diagrams, reviews, resource hub, remediation-factory attack-path, and SecureNow **path inspect** panel mount shared report when `runId` / `linkedRunId` present |
| **FND-116** | Cross-product conflict regression harness | Agent | **Expanded** — JSON oracle adds sealed historical replay + commit-block predicates; `Fnd116MountedExportConflictGateTests` + UI `fnd116-mounted-export-negative-controls` pin mounted export posture while conflict remains |
| **FND-118** | Representative production collection + scoped-absence receipts | Owner | Synthetic closeout done — [FND118](../architecture/FND118_OPERATIONAL_DEPENDENCY_COVERAGE.md) |

**Next engineering pick:** **FND-116** harness remainder, then **FND-115** bind/evidence + export regression (scoped UI; no new backend).

---

## Re-rank note (2026-12-07) — `cursor/fnd116-115-sn-ci-2916`

Agentable remainder for **FND-115 / FND-116 / FND-110 Activity export** landed on this branch:

- **FND-116:** sealed historical replay oracle rows + commit/export negative gate tests (API/UI).
- **FND-115:** engineering case link + finding-bound mounts on infra diagram report; resource-hub hop links carry `runId`.
- **FND-110:** Activity tab section nav + in-tab correction export affordance (same pin/export helpers as deliverables row).
- **CI:** PR workflow `pr-securenow-mock-path-inspect.yml` runs `@sn-fixture-path-inspect` on SecureNow standalone mock build.

## Re-rank note (2026-12-07) — second batch on `cursor/fnd116-115-sn-ci-2916`

**Shipped (this batch; item 9 workflow_dispatch/path-filter broadening explicitly skipped per owner)**

- **FND-111 4d:** `HumanAdjudicationPending` in `PreviewDistinct` grouping + Python `preview_distinct_notices` + regressions.
- **FND-115:** SecureNow mock Playwright — `runId` deep link, contradiction review mount, engineering case + hop resource evidence link.
- **FND-116:** `tests/assurance/fnd116/SQL_PAIRING.md` oracle ↔ SQL pairing doc.
- **FND-110:** mock Playwright Activity tab `assessmentCorrectionExport=1` deep link (`@fnd110-activity-export`).
- **Export honesty:** deliverables blocked when `unresolved_evidence_conflict` + UI/unit tests.
- **G-OPS-18 / FND-086:** cross-link from incremental equivalence doc to FND-116 oracle (pilot checklist alignment).

**Next top agentable slices (ranked)**

1. **FND-116** — extend SQL pairing when disposable staging adds new oracle rows.
2. **FND-110** — live SQL supersession proof for assessment correction pins (ops; UI slices closed).
3. **FND-115** — live disposable-storage preflight (**G-OPS-20**) before claiming staging contradiction mounts.

## Re-rank note (2026-12-07) — `cursor/release-agent-all-ten-2916`

Agentable Critical-queue items for **FND-110 / FND-115 / FND-116** are largely emptying after this batch; re-rank below is slice order only (not merge authorization, production enablement, or assessment scores).

**Shipped this batch**

- **FND-110:** run-detail `runId` supersession contract (**3c**); deliverables-row correction-status export parity (**3d**).
- **FND-115:** additional workbench mounts (remediation-factory attack-path, SecureNow path inspect panel).
- **FND-116:** cross-product conflict gate JSON oracle harness alongside existing merge harness.
- **Smoke:** finalization-owned chain audit / shared audit attribute alignment (trust-spine compile hygiene).

**Next top agentable slices (ranked)**

1. **FND-116** — sealed historical replay + mounted API/UI export negative controls on top of pinned gate oracle.
2. **FND-115** — bind alternative-level evidence + authorized case link on mounted surfaces; resource-hub `runId` deep links ([FND115](FND115_UNRESOLVED_CONTRADICTION_REVIEW.md) mounted audit remainder).
3. **FND-111 4d** — block notice-required paths when `HumanAdjudicationPending` (preview API already gates; wire consumers).

**Paused / owner-only (not agent batches)**

- **FND-108** **2b–2d** until **G-OPS-21** / **G-OPS-15** retention authority (**2c** resumes after **2b**).
- **FND-086** **1d–1e** — **G-OPS-18** pilot rehearsal + row closure.
- **FND-109 5c–5d**, **FND-111 4c**, **FND-118** live collection — governance / owner.
- **G-OPS-20** — FND-115 disposable storage-version preflight (human Azure operator); does not unblock UI mounts but gates staging pilot honesty.

## Suggested order for the next agent batch

1. **FND-116** remainder (historical replay + export/mount scenarios) on pinned oracle fixtures.
2. **FND-115** remainder — evidence/case bind on mounted report + focused export/browser regressions where in-repo harness exists.
3. **FND-111 4d** after **FND-116** if notice consumers are in scope; else defer to owner notice infra (**4c**).
4. Do not reopen **FND-108** agent execution until **G-OPS-21**; do not schedule assessment GTM cohort rows **M-90 / M-44 / M-91 / M-92** or V1.1 assurance **G-REAL-05 / G-ASSURANCE-02** as engineering batches.

## GTM gates (not engineering batches)

| Backlog | Role |
| --- | --- |
| **G-OPS-18** | Isolated incremental reuse / FND-086 **1d** |
| **G-OPS-21** | Historical retention — **FND-108** **2b**, FND-096 remainder |
| **G-OPS-22** | ENUM001 promotion |
| **G-OPS-02** | Process restart proof |
| **G-OPS-15** | Related retention / enablement |