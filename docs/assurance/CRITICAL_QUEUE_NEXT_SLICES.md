> **Scope:** Ordered follow-up slices for Critical queue items **FND-086**, **FND-108**, **FND-110**, **FND-111**, **FND-109** (remainder), and **FND-115+**. Not a merge authorization or production enablement plan.

# Critical queue — follow-up slices (items 1–6)

## 1. FND-086 — incremental equivalence (row stays open)

| Follow-up | Owner | Engineering slice | Done when |
| --- | --- | --- | --- |
| **1a. Versioned neighborhood cohort (added edge)** | Agent | `Versioned_added_relationship_uses_neighborhood_recompute_and_matches_full_oracle` on [#9841](https://github.com/joefrancisGA/ArchLucid/pull/9841) | Merged; CI green on `pr-incremental-equivalence` |
| **1b. Coalesced journal + versioned coordinator** | Agent | Mirror coalesced shadow inventory with bounded journal (two local `RelationshipAdded` receipts, bridge cloud ids) and same oracle check | Test admitted plan `neighborhood_recompute` + hop parity |
| **1c. Removal / whole-scope matrix** | Agent | Document that relationship **removal** stays `full_recompute` (versioned removal shadow); add regression that changed delivery without journal cloud id forces whole-scope | Recorded in [FND086_INCREMENTAL_EQUIVALENCE.md](FND086_INCREMENTAL_EQUIVALENCE.md) |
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
| **3b. Live `IHistoricalCampaignAuthority` successor approval** | Agent | Wire `ReadApprovedSuccessorAsync` to confirmed campaign outcome (not static catalog only) |
| **3c. Manifest / run-detail auto-bind** | Agent | Bind sealed manifest + architecture run detail without operator-pasted assessment id |
| **3d. Export parity** | Agent | Align correction status export across workbench surfaces |

**Next engineering pick:** **3b** (unblocks **FND-108** correction chain reads).

## 4. FND-111 — customer notices

| Follow-up | Owner | Slice |
| --- | --- | --- |
| **4a. Offline notice triage** | Done | `HistoricalCorrectionNoticePreview` |
| **4b. Campaign assessment hook** | Agent | `HistoricalCorrectionMaterialityAssessment` feeds notice recommendation (no delivery) |
| **4c. Authorized notification infra** | Owner / platform | Delivery tracking, obligation records, tenant dedupe — **no live notices** from engineering slices |
| **4d. Materiality + adjudication gate before send** | Agent after **4b** | Block `notice-required` when `HumanAdjudicationPending` (already in preview API) |

**Next engineering pick:** **4b** (land with **5b**).

## 5. FND-109 — materiality (remainder)

| Follow-up | Owner | Slice |
| --- | --- | --- |
| **5a. Default criteria + adjudication gate** | Done | [#9841](https://github.com/joefrancisGA/ArchLucid/pull/9841) |
| **5b. Campaign-level assessment** | Agent | `HistoricalCorrectionMaterialityAssessment.Assess` — rollup + gate + notice preview |
| **5c. Customer-specific criteria** | Owner / governance | Replace `DefaultHistoricalFindingMaterialityCriteria` via authorized config, not code default only |
| **5d. Live adjudication workflow** | Owner | Operator UI/API to clear pending findings with audit |

**Next engineering pick:** **5b** (this change set).

## 6. FND-115, FND-116, FND-118+ — conflicts and dependency completeness

| ID | Follow-up | Owner | Notes |
| --- | --- | --- | --- |
| **FND-115** | Mount unresolved contradiction report on Architecture / SecureNow workbenches | Agent (UI) | Backend closed — [FND115](assurance/FND115_UNRESOLVED_CONTRADICTION_REVIEW.md) |
| **FND-116** | Cross-product conflict regression harness | Agent | Reuse SecureNow synthetic worlds + decision gates |
| **FND-118** | Representative production collection + scoped-absence receipts | Owner | Synthetic closeout done — [FND118](architecture/FND118_OPERATIONAL_DEPENDENCY_COVERAGE.md) |

**Next engineering pick:** **FND-115** UI mount (scoped panel, no new backend).

---

## Suggested order for the next agent batch

1. Merge **#9841** and land **1b** (coalesced versioned cohort).
2. Land **5b** + **4b** (`HistoricalCorrectionMaterialityAssessment`).
3. **3b** successor approval wiring.
4. Pause **FND-108** execution until **G-OPS-21** answers **2b**.
5. **FND-115** UI mount when UI bandwidth is available.

## GTM gates (not engineering batches)

| Backlog | Role |
| --- | --- |
| **G-OPS-18** | Isolated incremental reuse / FND-086 **1d** |
| **G-OPS-21** | Historical retention — **FND-108** **2b**, FND-096 remainder |
| **G-OPS-22** | ENUM001 promotion |
| **G-OPS-02** | Process restart proof |
| **G-OPS-15** | Related retention / enablement |