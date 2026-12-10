> **Scope:** Historical follow-up notes for items **FND-086**–**FND-129** that are **closed on the engineering backlog** (2026-12-07). Active Cursor engineering picks start at **FND-130+** in [ACTIVE_TECHNICAL_BACKLOG.md](../ACTIVE_TECHNICAL_BACKLOG.md). Owner/staging remainder lives in [GTM_BACKLOG.md](../go-to-market/GTM_BACKLOG.md) (**G-ASSURANCE-22**–**41**, **G-OPS-18**–**28**) with pointers in each `FND*_ENGINEERING_CLOSEOUT.md`. Not a merge authorization or production enablement plan.

# Critical queue — follow-up slices (items 1–6) — archive

**Policy (2026-12-07):** Do not keep FND rows open when no Cursor-deliverable engineering remains. Sections 1–6 below are **archive** for shipped agent slices; **do not** reopen those FND IDs for owner-only work.

**Current engineering head:** **FND-137** risk-acceptance cluster through **FND-184** (test-governance **FND-167** closed per [FND167 engineering closeout](FND167_ENGINEERING_CLOSEOUT.md); **FND-168** / **FND-170** / **FND-172** per [FND157_168_170_172 engineering closeout](FND157_168_170_172_ENGINEERING_CLOSEOUT.md)). **FND-136** closed per [FND136 engineering closeout](FND136_ENGINEERING_CLOSEOUT.md); **FND-133** → [FND133 engineering closeout](FND133_ENGINEERING_CLOSEOUT.md) (**G-ASSURANCE-45** live maintenance). Longitudinal **FND-127**–**129** closed per [FND127_128_129 engineering closeout](FND127_128_129_ENGINEERING_CLOSEOUT.md). See [FND_ASSURANCE_AGENT_SLICES.md](FND_ASSURANCE_AGENT_SLICES.md) for optional agent catalog.

## 1. FND-086 — incremental equivalence (**closed** → **G-OPS-18**, closeout)

| Follow-up | Owner | Engineering slice | Done when |
| --- | --- | --- | --- |
| **1a. Versioned neighborhood cohort (added edge)** | Agent | `Versioned_added_relationship_uses_neighborhood_recompute_and_matches_full_oracle` | **Done** on `cursor/fnd-086-109-next-slice-7751` |
| **1b. Coalesced journal + versioned coordinator** | Agent | `Versioned_coalesced_relationship_additions_use_neighborhood_recompute_and_match_full_oracle` | **Done** — `neighborhood_recompute` + hop parity |
| **1c. Removal / whole-scope matrix** | Agent | Doc + `Relationship_added_without_cloud_resource_id_requires_whole_scope` | **Done** — [FND086_INCREMENTAL_EQUIVALENCE.md](FND086_INCREMENTAL_EQUIVALENCE.md) |
| **1d. Release cohort rehearsal** | Owner + **G-OPS-18** | Enable `EnableDependencyAwareAnalysisReuse` in isolated pilot; pin Worker equivalence TRX from [pr-securenow-restart-rehearsal](../../.github/workflows/pr-securenow-restart-rehearsal.yml) | Published run URL + SHA on release evidence; not agent-only |
| **1e. Row closure** | Owner | Close FND-086 only after **1b–1d** evidence or explicit deferral to GTM | **Done** — [FND086_ENGINEERING_CLOSEOUT.md](FND086_ENGINEERING_CLOSEOUT.md); pilot → **G-OPS-18** |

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
| **3c. Manifest / run-detail auto-bind** | Agent | Bind sealed manifest + architecture run detail without operator-pasted assessment id | **Done (contract)** — run detail strip + sealed-records scoped list + manifest detail auto-load via `resolveRunDetailAssessmentCorrectionPin` / `sealedAssessmentCorrectionPinReady`. Live SQL staging proof remains optional ops. |
| **3d. Export parity** | Agent | Align correction status export across workbench surfaces | **Done (UI)** — auto-loaded run-detail panel plus deliverables-row affordance (`RunDetailAssessmentCorrectionStatusArtifactsAffordance`) reuses panel download / `triggerAssessmentCorrectionStatusExportDownload` (no duplicate fetch; tabbed Activity deep-link with export param). |

**Next engineering pick:** agent slices **3c–3d** closed; row stays open for optional live SQL supersession proof only (ops).

## 4. FND-111 — customer notices

| Follow-up | Owner | Slice |
| --- | --- | --- |
| **4a. Offline notice triage** | Done | `HistoricalCorrectionNoticePreview` |
| **4b. Campaign assessment hook** | Agent | `HistoricalCorrectionMaterialityAssessment` (public API; coordinator wiring deferred) | **Done** offline |
| **4c. Authorized notification infra** | Owner / platform | Delivery tracking, obligation records, tenant dedupe — **no live notices** from engineering slices |
| **4d. Materiality + adjudication gate before send** | Done (agent) | `Preview`, `PreviewDistinct`, and `scripts/assurance/evaluate_correction_notice.py` block `notice-required` when adjudication is pending |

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
| **FND-115** | Mount unresolved contradiction report on Architecture / SecureNow workbenches | Agent (UI) | **Done (agent slice)** — shared mount on workbenches; hub/diagrams/drift/diagram-reconcile/reviews/path inspect; `runId` deep links; engineering case link on `EvidenceContradictionReviewMount` when authorized |
| **FND-116** | Cross-product conflict regression harness | Agent | **Done (agent slice)** — JSON oracle (historical snapshot round-trip, sealed replay, commit-block predicates); `Fnd116MountedExportConflictGateTests` + mounted export negative controls |
| **FND-118** | Representative production collection + scoped-absence receipts | Owner (**G-ASSURANCE-22**) | **Engineering row closed 2026-12-07** — [FND118_ENGINEERING_CLOSEOUT](FND118_ENGINEERING_CLOSEOUT.md) |

**Next engineering pick:** **FND-111 4c** (owner notice delivery) or **FND-118** scoped-absence receipts where agent-owned; **FND-108** blocked on **G-OPS-21**.

---

## Current head (2026-12-07) — `cursor/fnd-assurance-batch32-2916`

Agent-owned assurance slice catalog: [FND_ASSURANCE_AGENT_SLICES.md](FND_ASSURANCE_AGENT_SLICES.md) (optional scripts, JSON oracles, PR workflows — not merge authorization).

Consolidated status after FND-116/115/110/111 engineering slices on this branch (not merge authorization).

**Shipped**

| Area | Evidence |
| --- | --- |
| **FND-116** | JSON oracle (incl. `commit-output-integrity-conflict-gate`); mounted export gates; `SQL_PAIRING.md`; deliverables conflict block |
| **FND-115** | Hub / diagrams / drift / diagram-reconcile mocks + parity vitest; finding inspect + remediation path inspect covered in tests |
| **FND-110** | `Fnd110AssessmentCorrectionPinHttpIntegrationTests` + run-detail / Activity export; [FND110_LIVE_SUPERSESSION_PROOF.md](FND110_LIVE_SUPERSESSION_PROOF.md); `@fnd110-activity-export` |
| **FND-109** | [FND109_CUSTOMER_CRITERIA_HOOKPOINTS.md](FND109_CUSTOMER_CRITERIA_HOOKPOINTS.md) (5c hookpoints doc) |
| **UI** | `GoldenManifestExportMenu.behavior.test.tsx` pins deliverables `exportBlockedReason` wiring |
| **FND-111** | **4d** adjudication gate; **4c** guard tests; [FND111_NOTICE_PREVIEW_ADJUDICATION_PARITY.md](FND111_NOTICE_PREVIEW_ADJUDICATION_PARITY.md) |
| **FND-086 / G-OPS-18** | Pilot evidence attachment bullets in [FND086_INCREMENTAL_EQUIVALENCE.md](FND086_INCREMENTAL_EQUIVALENCE.md) |
| **CI** | `pr-securenow-mock-path-inspect.yml`, `pr-fnd110-mock-activity-export.yml`, `pr-fnd115-architecture-hub-contradiction.yml` |

**Next agentable (ranked)**

1. **FND-086 1d–1e** — owner **G-OPS-18** pilot rehearsal (post-rehearsal checklist on `print_fnd086_gops18_pilot_evidence_template.py`); attach shadow TRX on sign-off.
2. **FND-110** — execute live supersession proof on disposable staging (manual catalog `fnd-110-live-supersession-disposable-sql`); agent mounts closed.
3. **FND-122** — production custodian activation / live rehearsal (row open); offline harness agent-closed.
4. **FND-118** — owner live collection receipts (engineering oracle closed).
5. **FND-108** — agent **2c** after **G-OPS-21** (paused).

**Paused / owner-only**

- **FND-108** **2b–2d** until **G-OPS-21** — see [FND108_HOST_ADAPTER_SLICE.md](FND108_HOST_ADAPTER_SLICE.md).
- **FND-086** **1d–1e** — **G-OPS-18** pilot + row closure.
- **FND-111 4c** delivery infra; **FND-109 5c–5d**; **FND-118** live collection.
- **G-OPS-20** — disposable storage-version preflight (human Azure); **not** an engineering batch.

## Batch 10 lane (agent-owned) — `cursor/fnd-assurance-batch10-2916`

| # | Slice | Workflow / harness | Done when |
| --- | --- | --- | --- |
| **B10-1** | FND-109 Python materiality parity | `evaluate_materiality_assessment.py` + `test_evaluate_materiality_assessment.py` | JSON oracle passes in Python + C# |
| **B10-2** | Correction chain oracle | `correction-chain-oracle-cases.json` + `HistoricalCorrectionChainOracleHarnessTests` | Assess + `PreviewDistinct` buckets pinned |
| **B10-3** | Optional slices PR smoke | `pr-optional-agent-slices-smoke.yml` + `run_optional_agent_slices_pr_smoke.sh` | Path-filtered PR job green |
| **B10-4** | FND-115 engineering-case deep link | `@fnd115-engineering-case-deep-link` Playwright | Proxy impacts URL + run/finding pin |
| **B10-5** | FND-110 Activity export artifacts | `@fnd110-activity-export` download assertions | Filename + blob `originalSealed` pin |
| **B10-6** | FND-116 SQL pairing guard | `test_fnd116_sql_pairing_doc.py` | Pairing doc ↔ harness files |
| **B10-7** | Manifest detail HTTP wire shape | `Fnd110AssessmentCorrectionPinHttpIntegrationTests` JSON contract test | camelCase consumer fields |
| **B10-8** | FND-118 SecureNow offline replay oracle | `scoped-absence-oracle-cases.json` expansion | Harness kinds for offline replay |
| **B10-9** | Activity tab FND-116 block coherence | `run-detail-activity-tab-fnd116-export-block-coherence.test.tsx` | Same block line as deliverables |
| **B10-10** | Index linkage | [FND_ASSURANCE_AGENT_SLICES.md](FND_ASSURANCE_AGENT_SLICES.md) rows for B10-1–B10-9 | This table + index updated |

Full optional runner: `bash scripts/ci/run_optional_agent_slices.sh` (includes B10 Python guards).

## Batch 11 lane (agent-owned) — `cursor/fnd-assurance-batch11-2916`

| # | Slice | Workflow / harness | Done when |
| --- | --- | --- | --- |
| **B11-1** | Correction-chain Python leg | `test_correction_chain_oracle.py` | Chain JSON passes assess + `preview_distinct` |
| **B11-2** | FND-118 in PR smoke dotnet | `run_optional_agent_slices_pr_smoke.sh` | `Fnd118ScopedAbsenceOracleHarnessTests` in job |
| **B11-3** | Sealed-manifest export E2E | `@fnd110-sealed-manifest` | Download filename + blob pin |
| **B11-4** | Manifest wire ↔ UI pin | `manifest-detail-http-wire-contract.test.tsx` | Api view maps to descriptor pin |
| **B11-5** | FND-116 conflict-gate smoke | `test_fnd116_conflict_gate_cases_smoke.py` | Schema + id union with print harness |
| **B11-6** | Engineering impacts return nav | `engineering-coverage-impacts` shell + `@fnd115-engineering-case-deep-link` | Return to diagram reconcile |
| **B11-7** | Evidence tab FND-116 coherence | `run-detail-evidence-tab-fnd116-export-block-coherence.test.tsx` | Same block line as deliverables |
| **B11-8** | FND-109/111 joint Python | `test_fnd109_111_materiality_notice_joint.py` | Pending adjudication blocks notice |
| **B11-9** | Optional smoke path triggers | `pr-optional-agent-slices-smoke.yml` | FND-110 mock E2E paths listed |
| **B11-10** | Index linkage | [FND_ASSURANCE_AGENT_SLICES.md](FND_ASSURANCE_AGENT_SLICES.md) | B11 rows documented |

## Batch 12 lane (agent-owned) — `cursor/fnd-assurance-batch12-2916`

| # | Slice | Workflow / harness | Done when |
| --- | --- | --- | --- |
| **B12-1** | Narrow FND-110 Api HTTP in PR smoke | `run_optional_agent_slices_pr_smoke.sh` | Single JSON contract test only |
| **B12-2** | Engineering impacts shell E2E | `@fnd115-engineering-impacts-shell` | No return link without `snapshotId` |
| **B12-3** | Hub/drift snapshot pin tests | Resource hub + drift vitest | `snapshotId` forwarded to contradiction report |
| **B12-4** | Signed-records wire contract | `SignedRecordsListClient.http-wire-contract.test.tsx` | Shared `FND110_API_WIRE` golden |
| **B12-5** | FND-116 cases smoke hardening | `test_fnd116_conflict_gate_cases_smoke.py` | Duplicate id + kind enum guard |
| **B12-6** | FND-115 script catalog tag | `run_fnd115_workbench_contradiction_e2e.sh` + manual catalog | Deep-link + impacts-shell tags documented |
| **B12-7** | Governance tab exports + coherence | `RunDetailGovernanceTabComposition` + vitest | Same FND-116 block line as other tabs |
| **B12-8** | Chain negative scope case | `correction-chain-oracle-cases.json` | `scopeVerified: false` → review-required |
| **B12-9** | Impacts shell vitest | `EngineeringCoverageGapImpactsShellClient.test.tsx` | Return href only with snapshot pin |
| **B12-10** | Index linkage | [FND_ASSURANCE_AGENT_SLICES.md](FND_ASSURANCE_AGENT_SLICES.md) | B12 rows documented |

## Batch 13 lane (agent-owned) — `cursor/fnd-assurance-batch13-2916`

| # | Slice | Workflow / harness | Done when |
| --- | --- | --- | --- |
| **B13-1** | Diagram-reconcile + reviews graph snapshot pins | `DiagramReconcileWorkbenchClient.test.tsx`, `load-scoped-contradiction-checklist.test.ts` | `snapshotId` / `graphSnapshotId` forwarded |
| **B13-2** | Remediation path inspect snapshot pin | `SecurityEvidencePathInspectPanel.fnd115-snapshot-pin.test.tsx` | `snapshotId` + `linkedRunId` on contradiction stub |
| **B13-3** | Chain oracle inconclusive + unresolved obligation | `correction-chain-oracle-cases.json` | Assess + distinct buckets pinned |
| **B13-4** | PreviewDistinct Python parity | `test_notice_preview_distinct_parity.py` | Matches C# distinct oracle JSON |
| **B13-5** | Joint FND-109/111 in PR smoke | `run_optional_agent_slices_pr_smoke.sh` | Joint + distinct Python legs run |
| **B13-6** | FND-115 impacts-shell CI matrix | `pr-fnd115-architecture-hub-contradiction.yml` | `@fnd115-engineering-impacts-shell` job (batch 12 tag; batch 13 verifies matrix) |
| **B13-7** | FND-116 tab coherence helper | `run-detail-fnd116-export-block-coherence-test-helpers.tsx` | Activity/Evidence/Governance tests share asserts |
| **B13-8** | Manifest list ↔ detail pin coherence | `fnd110-manifest-list-detail-pin-coherence.test.ts` | Shared assessment id + descriptor rules |
| **B13-9** | PreviewDistinct + print FND-116 in PR smoke | `run_optional_agent_slices_pr_smoke.sh` | Distinct dotnet harness + print script |
| **B13-10** | Index linkage | [FND_ASSURANCE_AGENT_SLICES.md](FND_ASSURANCE_AGENT_SLICES.md) | B13 rows documented |

## Batch 14 lane (agent-owned) — `cursor/fnd-assurance-batch14-2916`

| # | Slice | Workflow / harness | Done when |
| --- | --- | --- | --- |
| **B14-1** | Diagrams workbench snapshot pin | `DiagramsWorkbenchClient.fnd115-snapshot-pin.test.tsx` | `runId` + `snapshotId` on contradiction report |
| **B14-2** | Attack-path report snapshot pin | `RemediationFactoryAttackPathReportSection.fnd115-snapshot-pin.test.tsx` | `linkedRunId` + `snapshotId` stub attrs |
| **B14-3** | Chain `RecordedRequired` row | `correction-chain-oracle-cases.json` | Notice/distinct buckets pinned |
| **B14-4** | Notice preview Python parity | `test_notice_preview_parity.py` | Matches `notice-preview-parity-cases.json` |
| **B14-5** | Full optional runner parity | `run_optional_agent_slices.sh` | Preview + distinct Python legs documented |
| **B14-6** | Create-home graph snapshot → mount | `ArchitectureFindingsDualPane` + dual-pane vitest | `evidenceGraphSnapshotId` threaded |
| **B14-7** | FND-116 helper fixture test | `run-detail-fnd116-export-block-coherence-test-helpers.test.tsx` | Shared coverage pins blocked line |
| **B14-8** | Sealed list ↔ detail E2E | `@fnd110-sealed-manifest-list-detail` Playwright | Same run pin on list navigation |
| **B14-9** | PR smoke path filters | `pr-optional-agent-slices-smoke.yml` | `fnd111` parity JSON + preview scripts |
| **B14-10** | Index linkage | [FND_ASSURANCE_AGENT_SLICES.md](FND_ASSURANCE_AGENT_SLICES.md) | B14 rows documented |

## Batch 15 lane (agent-owned) — `cursor/fnd-assurance-batch15-2916`

| # | Slice | Workflow / harness | Done when |
| --- | --- | --- | --- |
| **B15-1** | Notice preview C# + Python in PR smoke | `HistoricalCorrectionNoticePreviewParityHarnessTests` + `test_notice_preview_parity.py` | PR smoke dotnet filter includes preview harness |
| **B15-2** | Resource hub engineering shell href | `ResourceHubSnapshotEvidenceContradiction.engineering-impacts-shell-href.test.tsx` | `snapshotId` on impacts shell query |
| **B15-3** | FND-116 print negative control | `test_print_fnd116_harness_evidence.py` | Missing cases file exits non-zero |
| **B15-4** | Joint notice mini-fixture expansion | `joint-materiality-notice-mini.json` + joint Python | Log-only + adjudication-block cases |
| **B15-5** | FND-110 Playwright matrix | `pr-fnd110-mock-activity-export.yml` | `@fnd110-sealed-manifest` grep job |
| **B15-6** | Diagram-reconcile report pin | `DiagramReconcileWorkbenchClient.fnd115-contradiction-report-pin.test.tsx` | `InfraDiagramUnresolvedContradictionReport` props |
| **B15-7** | Mount + hook snapshot threading | `EvidenceContradictionReviewMount.test.tsx`, `use-evidence-contradiction-engineering-case-link.test.tsx` | `snapshotId` on shell href |
| **B15-8** | Chain RecordedRequired without adjudication | `correction-chain-oracle-cases.json` | `notice-required` distinct bucket |
| **B15-9** | Batch 10–15 index summary | [FND_ASSURANCE_AGENT_SLICES.md](FND_ASSURANCE_AGENT_SLICES.md) | Table + runner cross-refs |
| **B15-10** | Index linkage | This file | B15 lane documented |

## Batch 16 lane (agent-owned) — `cursor/fnd-assurance-batch16-2916`

| # | Slice | Workflow / harness | Done when |
| --- | --- | --- | --- |
| **B16-1** | Drift engineering shell href vitest | `DriftSnapshotEvidenceCoverage.engineering-impacts-shell-href.test.tsx` | `snapshotId` on impacts shell query |
| **B16-2** | Distinct oracle dedupe | `test_evaluate_correction_notice_adjudication.py` | JSON distinct parity only in `test_notice_preview_distinct_parity.py` |
| **B16-3** | FND-116 schema version guard | `test_fnd116_conflict_gate_cases_smoke.py` | Rejects unsupported `schemaVersion` |
| **B16-4** | Create-home graph snapshot pin | `RunDetailPageViewCreateHome.scoped-contradiction.test.tsx` | `evidenceGraphSnapshotId` threaded to workspace |
| **B16-5** | Optional runner completion banner | `run_optional_agent_slices.sh` | Batches 10–16 legs called out in finish line |
| **B16-6** | Chain VerifiedNoChange + RecordedRequired | `correction-chain-oracle-cases.json` | `notice-required` without adjudication |
| **B16-7** | FND-115 workflow path filters | `pr-fnd115-architecture-hub-contradiction.yml` | Drift href + diagram-reconcile pin vitest paths |
| **B16-8** | Sealed list Playwright hardening | `@fnd110-sealed-manifest-list-detail` | Table test id + **Open finalized record** link |
| **B16-9** | Preview parity runner coverage | `run_optional_agent_slices.sh` | Notice preview + distinct Python legs in full runner |
| **B16-10** | Index linkage | [FND_ASSURANCE_AGENT_SLICES.md](FND_ASSURANCE_AGENT_SLICES.md) | B16 rows documented |

## Batch 17 lane (agent-owned) — `cursor/fnd-assurance-batch17-2916`

| # | Slice | Workflow / harness | Done when |
| --- | --- | --- | --- |
| **B17-1** | Hub + drift engineering href Playwright | `@fnd115-architecture-hub`, `@fnd115-drift-workbench` | Impacts link query includes `snapshotId` |
| **B17-2** | Create-home engineering impacts E2E | `@fnd115-architecture-create-home` | Create-home chrome + graph snapshot on impacts href |
| **B17-3** | PR smoke chain JSON path filter | `pr-optional-agent-slices-smoke.yml` | Explicit `correction-chain-oracle-cases.json` path |
| **B17-4** | Chain unverified no-change negative | `correction-chain-oracle-cases.json` | `VerifiedNoChange` + `scopeVerified: false` → `review-required` |
| **B17-5** | Notice parity adjudication + RecordedRequired | `notice-preview-parity-cases.json` | Pending adjudication blocks `notice-required` |
| **B17-6** | Drift infra report parity | `DriftSnapshotEvidenceCoverage.contradiction-snapshot.test.tsx` | `coverage.evidenceArtifactId` matches `snapshotId` |
| **B17-7** | Manual catalog drift vitest slice | `fnd-assurance-manual-slice-catalog.yml` | `fnd-115-drift-engineering-href-vitest` option |
| **B17-8** | FND-110 list-detail matrix leg | `pr-fnd110-mock-activity-export.yml` | `@fnd110-sealed-manifest-list-detail` job |
| **B17-9** | Optional runner banner | `run_optional_agent_slices.sh` | Batches 10–17 called out |
| **B17-10** | Index + restack note | [FND_ASSURANCE_AGENT_SLICES.md](FND_ASSURANCE_AGENT_SLICES.md) | Batch 17 + assurance PR stack merge order |

## Batch 18 lane (agent-owned) — `cursor/fnd-assurance-batch18-2916`

| # | Slice | Workflow / harness | Done when |
| --- | --- | --- | --- |
| **B18-1** | Diagrams workbench impacts href | `@fnd115-diagrams-workbench` | `snapshotId` on engineering impacts query |
| **B18-2** | Dedicated create-home run id | `FND115_CREATE_HOME_RUN_ID` + mock API | Workbench FND-115 SSR uses `fixtureFnd115ContradictionRun` |
| **B18-3** | PR smoke JSON comment | `run_optional_agent_slices_pr_smoke.sh` | Chain + notice JSON files documented in header |
| **B18-4** | Chain RecordedRequired unverified | `correction-chain-oracle-cases.json` | `review-required` when scope not verified |
| **B18-5** | Distinct adjudication + RecordedRequired | `notice-preview-distinct-parity-cases.json` | Pending adjudication blocks bucket |
| **B18-6** | Hub contradiction coverage pin | `ResourceHubSnapshotEvidenceContradiction.test.tsx` | `coverage.evidenceArtifactId` matches `snapshotId` |
| **B18-7** | PR smoke distinct JSON path | `pr-optional-agent-slices-smoke.yml` | `notice-preview-distinct-parity-cases.json` listed |
| **B18-8** | Sealed list-detail export pin | `@fnd110-sealed-manifest-list-detail` | Download blob matches detail spec |
| **B18-9** | Optional runner banner | `run_optional_agent_slices.sh` | Batches 10–18 called out |
| **B18-10** | Index + FND-115 script tags | [FND_ASSURANCE_AGENT_SLICES.md](FND_ASSURANCE_AGENT_SLICES.md) + `run_fnd115_workbench_contradiction_e2e.sh` | Batch 18 + create-home tag |

## Batch 19 lane (agent-owned) — `cursor/fnd-assurance-batch19-2916`

| # | Slice | Workflow / harness | Done when |
| --- | --- | --- | --- |
| **B19-1** | Diagram-reconcile impacts href | `@fnd115-diagram-reconcile` | `snapshotId` on engineering impacts query |
| **B19-2** | Create-home engineering routes helper | `registerFnd115CreateHomeEngineeringRoutes` | DRY create-home Playwright stubs |
| **B19-3** | Chain unresolved unverified | `correction-chain-oracle-cases.json` | `review-required` bucket |
| **B19-4** | Notice Inconclusive + RecordedRequired | `notice-preview-parity-cases.json` | `notice-required` when obligation recorded |
| **B19-5** | Hub engineering-case hook vitest | `ResourceHubSnapshotEvidenceContradiction.engineering-case-hook.test.tsx` | Hook receives `snapshotId` |
| **B19-6** | Diagram-reconcile coverage pin | `DiagramReconcileWorkbenchClient.fnd115-contradiction-report-pin.test.tsx` | `coverage.evidenceArtifactId` |
| **B19-7** | Sealed list open by test id | `signed-record-open-{runId}` + list-detail E2E | Table CTA pin, not link name only |
| **B19-8** | Manual catalog optional runner | `fnd-assurance-manual-slice-catalog.yml` | Batches 10–18 note on full runner |
| **B19-9** | Optional runner banner | `run_optional_agent_slices.sh` | Batches 10–19 |
| **B19-10** | Index linkage | [FND_ASSURANCE_AGENT_SLICES.md](FND_ASSURANCE_AGENT_SLICES.md) | Batch 19 documented |

## Batch 20 lane (agent-owned) — `cursor/fnd-assurance-batch20-2916`

| # | Slice | Workflow / harness | Done when |
| --- | --- | --- | --- |
| **B20-1** | Deep-link impacts popup pin | `@fnd115-engineering-case-deep-link` | Popup URL includes `snapshotId` |
| **B20-2** | Contradiction mock `runId` option | `registerFnd115ContradictionMockRoutes` | Create-home vs workbench run bodies |
| **B20-3** | Distinct unverified scope guard | `test_notice_preview_distinct_parity.py` | `ValueError` negative control |
| **B20-4** | Chain inconclusive + RecordedRequired | `correction-chain-oracle-cases.json` | Adjudication blocks notice |
| **B20-5** | Sealed list open test id unit test | `SignedRecordsListTable.test.tsx` | `signed-record-open-{runId}` |
| **B20-6** | Diagrams workbench snapshot pin | `DiagramsWorkbenchClient.fnd115-snapshot-pin.test.tsx` | `runId` + `snapshotId` on contradiction report |
| **B20-7** | FND-110 workflow path | `pr-fnd110-mock-activity-export.yml` | `SignedRecordsListTable.tsx` triggers job |
| **B20-8** | FND-115 script diagram-reconcile note | `run_fnd115_workbench_contradiction_e2e.sh` | href pin documented in header |
| **B20-9** | Optional runner banner | `run_optional_agent_slices.sh` | Batches 10–20 |
| **B20-10** | Index linkage | [FND_ASSURANCE_AGENT_SLICES.md](FND_ASSURANCE_AGENT_SLICES.md) | Batch 20 documented |

## Batch 21 lane (agent-owned) — `cursor/fnd-assurance-batch21-2916`

| # | Slice | Workflow / harness | Done when |
| --- | --- | --- | --- |
| **B21-1** | Diagrams workbench coverage pin | `DiagramsWorkbenchClient.fnd115-snapshot-pin.test.tsx` | `waitFor` on `coverage.evidenceArtifactId` |
| **B21-2** | Engineering impacts positive snapshot E2E | `@fnd115-engineering-impacts-shell` | Return link visible with `snapshotId` |
| **B21-3** | Contradiction review CI matrix | `@fnd115-contradiction-review` | PR workflow matrix + path filters |
| **B21-4** | Attack-path + path-inspect coverage | FND-115 snapshot vitest siblings | `coverage.evidenceArtifactId` forwarded |
| **B21-5** | Materiality oracle expansion | `materiality-assessment-oracle-cases.json` | Inconclusive + scope-unverified rows |
| **B21-6** | Joint mini inconclusive row | `joint-materiality-notice-mini.json` | `hasComparableEvidenceCoverage: false` |
| **B21-7** | Notice preview schema guard | `test_notice_preview_parity.py` | Rejects unsupported `schemaVersion` |
| **B21-8** | FND-110 deliverables export E2E | `@fnd110-deliverables-correction-export` | Evidence tab affordance download |
| **B21-9** | FND-115 vitest path filters | `pr-fnd115-architecture-hub-contradiction.yml` | Diagrams/attack-path/path-inspect pins |
| **B21-10** | Fixture export + index | `registerFnd115EngineeringCaseRoutes` + slice index | Batch 21 documented; runner banner 10–21 |

## Batch 22 lane (agent-owned) — `cursor/fnd-assurance-batch22-2916`

| # | Slice | Workflow / harness | Done when |
| --- | --- | --- | --- |
| **B22-1** | PreviewDistinct schema guard | `test_notice_preview_distinct_parity.py` | Rejects unsupported `schemaVersion` |
| **B22-2** | Materiality + chain schema guards | `test_evaluate_materiality_assessment.py`, `test_correction_chain_oracle.py` | Negative `schemaVersion` controls |
| **B22-3** | Linked-run mount coverage | `fnd115-linked-run-contradiction-mount.parity.test.tsx` | `coverage.evidenceArtifactId` on drift + hub |
| **B22-4** | Impacts shell `findingId` E2E | `@fnd115-engineering-impacts-shell` | Return href includes `findingId` |
| **B22-5** | Path inspect engineering href pins | `@sn-fixture-path-inspect` | Impacts link includes `snapshotId` + `findingId` |
| **B22-6** | Distinct inconclusive row | `notice-preview-distinct-parity-cases.json` | `review-required` bucket |
| **B22-7** | Joint scope-unverified material | `joint-materiality-notice-mini.json` | Severity change + `scopeVerified: false` |
| **B22-8** | FND-110 Overview strip E2E | `@fnd110-overview-correction-strip` | Panel auto-load on `reviewTab=overview` |
| **B22-9** | CI + manual catalog | PR path filters + `fnd-assurance-manual-slice-catalog.yml` | New dispatch options + workflow paths |
| **B22-10** | Index + runner banner | Slice index + `run_optional_agent_slices.sh` | Batch 22 documented; banner **10–22** |

## Batch 24 lane (agent-owned) — `cursor/fnd-assurance-batch24-2916`

| # | Slice | Workflow / harness | Done when |
| --- | --- | --- | --- |
| **B24-1** | FND-119–121 optional runner | `run_optional_agent_slices.sh` | Python smoke + dotnet harness legs for 119/120/121 |
| **B24-2** | PR smoke offline legs | `run_optional_agent_slices_pr_smoke.sh` + path filters | FND-118–122 Python + FND-122 dotnet in PR job |
| **B24-3** | FND-118 Python mirror index | `FND_ASSURANCE_AGENT_SLICES.md` + `test_fnd118_scoped_absence_oracle.py` | Table cites Python smoke |
| **B24-4** | Manual catalog dispatch | `fnd-assurance-manual-slice-catalog.yml` | 119–121, remediation-factory, governance export entries |
| **B24-5** | Remediation-factory mock | `@fnd115-remediation-factory-attack-path` | Attack-path contradiction on governance factory |
| **B24-6** | FND-115 script tag | `run_fnd115_workbench_contradiction_e2e.sh` | Catalog documents remediation-factory tag |
| **B24-7** | Joint + distinct oracle rows | `joint-materiality-notice-mini.json`, distinct parity JSON | `RecordedRequired` notice + pending-adjudication mix |
| **B24-8** | Governance tab download | `@fnd110-governance-correction-export` | Policies tab export filename + body pin |
| **B24-9** | FND-110 / FND-115 CI matrix | `pr-fnd110-mock-activity-export`, `pr-fnd115-architecture-hub-contradiction` | New grep legs in matrix |
| **B24-10** | Index + runner banner | Slice index + optional runner | Batch 24 documented; banner **10–24** |

## Batch 25 lane (agent-owned) — `cursor/fnd-assurance-batch25-2916`

Stack base: **`cursor/fnd-assurance-batch24-2916`** (merge **#10059** before **#10057** close-out).

| # | Slice | Workflow / harness | Done when |
| --- | --- | --- | --- |
| **B25-1** | Merge hygiene doc | PR body + queue **Next agentable** | Prefer #10059 → batch 25; close #10057 |
| **B25-2** | Batch-23 pin catch-up | Joint guard + materiality/chain JSON + hub/deep-link `findingId` | Pins on branch when 23 not merged |
| **B25-3** | FND-119 preview smoke | `test_fnd119_continuity_preview_oracle_smoke.py` + optional runner | Preview JSON schema guarded |
| **B25-4** | FND-119/120 schema guards | Continuity + policy Python smoke | Rejects `schemaVersion` 99 |
| **B25-5** | FND-110 Evidence export tag | `@fnd110-evidence-correction-export` | Evidence tab download in CI matrix |
| **B25-6** | Create-home popup `findingId` | `@fnd115-architecture-create-home` | Popup URL pins finding + snapshot |
| **B25-7** | PR smoke FND-119/120 dotnet | `run_optional_agent_slices_pr_smoke.sh` | Harness legs in fast PR job |
| **B25-8** | FND-122 discoverability | Manual catalog + `FND_ASSURANCE_AGENT_SLICES.md` | Links to offline + operational-plan workflows |
| **B25-9** | Oracle expansions | Chain unresolved inconclusive + distinct mixed-input conflict | Python oracles green |
| **B25-10** | Index + banner **10–25** | Slice tables + optional runner finish line | Batch 25 documented |

## Batch 26 lane (agent-owned) — `cursor/fnd-assurance-batch26-2916`

Stack after batch 25 lands (or stack on **#10062** until **#10059** merges).

| # | Slice | Workflow / harness | Done when |
| --- | --- | --- | --- |
| **B26-1** | FND-086 pilot evidence template | `print_fnd086_gops18_pilot_evidence_template.py` | Ops copy-paste block without credentials |
| **B26-2** | FND-086 doc smoke | `test_fnd086_assurance_doc_smoke.py` | Doc ↔ fixtures ↔ FND-116 ids |
| **B26-3** | FND-086 pinned shadow leg | `verify_incremental_equivalence.py` + `fnd086-new-path.json` | Optional runner invokes shadow pass |
| **B26-4** | FND-116 SQL pairing clarity | `SQL_PAIRING.md` commit-output note | Documents App.Tests vs focused-api-sql gap |
| **B26-5** | FND-116 ↔ FND-086 crosslink test | `test_fnd116_sql_pairing_doc.py` | Pilot doc cites pairing + focused SQL |
| **B26-6** | FND-110 live proof crosslink | `FND110_LIVE_SUPERSESSION_PROOF.md` | Points to G-OPS-18 template script |
| **B26-7** | PR smoke FND-086 legs | `run_optional_agent_slices_pr_smoke.sh` | Fast doc/template smoke in PR job |
| **B26-8** | Manual catalog FND-086 | `fnd-assurance-manual-slice-catalog.yml` | Dispatch entries for shadow + template |
| **B26-9** | Merge hygiene | Close **#10057** | Superseded by batches 24–26 |
| **B26-10** | Index + banner **10–26** | Slice tables + optional runner | Batch 26 documented |

## Batch 27 lane (agent-owned) — `cursor/fnd-assurance-batch27-2916`

| # | Slice | Workflow / harness | Done when |
| --- | --- | --- | --- |
| **B27-1** | FND-086 control-change shadow | `test_fnd086_control_change_shadow_smoke.py` + PR smoke | `recompute_complete_domain` pinned |
| **B27-2** | FND-116 commit gate dotnet | `Fnd116CommitConflictGateTests` in optional/PR smoke | Pairing doc names harness method |
| **B27-3** | FND-110 template FND-116 line | `print_fnd110_live_supersession_proof_template.py` | Supersession + pilot crosslink |
| **B27-4** | FND-121 PR smoke dotnet | `run_optional_agent_slices_pr_smoke.sh` | Symmetry with 119/120 |
| **B27-5** | Hub vitest `findingId` | `engineering-impacts-shell-href.test.tsx` | Href pins finding |
| **B27-6** | Batch lane index ratchet | `test_assurance_batch_lane_index_ratchet.py` | Queue batches ⊆ index |
| **B27-7** | SQL pairing commit row | `SQL_PAIRING.md` | Documents App.Tests vs SQL gap |
| **B27-8** | PR workflow paths | `pr-optional-agent-slices-smoke.yml` | New test paths listed |
| **B27-9** | Cherry-pick batch 26 | Same branch as 27 | Trunk receives 26 if #10066 stuck |
| **B27-10** | Index + banner **10–27** | Slice tables + optional runner | Batch 27 documented |

## Batch 28 lane (agent-owned) — `cursor/fnd-assurance-batch28-2916`

| # | Slice | Workflow / harness | Done when |
| --- | --- | --- | --- |
| **B28-1** | FND-086 dual shadow | Full optional runner (new-path + control-change SHA) | Both pinned shadows in runner |
| **B28-2** | FND-116 SQL adjunct | `SQL_PAIRING.md` PreSeal row + doc test | Commit oracle linked to focused SQL |
| **B28-3** | FND-116 job summary | `pr-focused-api-sql.yml` step summary | Commit-gate filter echoed in summary |
| **B28-4** | FND-110 SQL template | `print_fnd110` Persistence.Tests line | Supersession proof checklist |
| **B28-5** | FND-115 drift/diagrams `findingId` | Vitest + `@fnd115-diagrams-workbench` | Href pins finding |
| **B28-6** | FND-122 ops discoverability | Manual catalog + index workflows | `pr-operational-plan-review` documented |
| **B28-7** | Merge playbook | `FND_ASSURANCE_AGENT_SLICES.md` | Stack/unstack guidance |
| **B28-8** | Queue refresh | **Next agentable** post-#10069 | Trunk merge hygiene closed |
| **B28-9** | SQL pairing tests | `test_fnd116_sql_pairing_doc.py` | PreSeal in focused cases |
| **B28-10** | Index + banner **10–28** | Slice tables + optional runner | Batch 28 documented |

## Batch 29 lane (agent-owned) — `cursor/fnd-assurance-batch29-2916`

| # | Slice | Workflow / harness | Done when |
| --- | --- | --- | --- |
| **B29-1** | G-OPS-18 owner checklist | `print_fnd086_gops18_pilot_evidence_template.py` | Post-rehearsal placeholders + smoke |
| **B29-2** | FND-116 commit-output SQL twin | `Fnd116CommitOutputIntegritySqlIntegrationTests` + focused cases | Oracle id ↔ disposable SQL |
| **B29-3** | FND-110 live catalog | `fnd-110-live-supersession-disposable-sql` | Operator dispatch commands |
| **B29-4** | FND-121 PR smoke parity | `test_optional_agent_slices_pr_smoke_parity.py` | 119/120/121 filters in both runners |
| **B29-5** | FND-118–120 joint guard | `test_fnd118_119_120_oracle_schema_joint_guard.py` | Shared schemaVersion ratchet |
| **B29-6** | FND-115 diagrams CI paths | `pr-optional-agent-slices-smoke.yml` | E2e-only diffs trigger smoke |
| **B29-7** | FND-122 discovery meta-smoke | `test_fnd122_offline_discovery_meta_smoke.py` | Rollback + ops workflow linked |
| **B29-8** | PR timing notes | `run_optional_agent_slices_pr_smoke.sh` summary | Soft budget in job summary |
| **B29-9** | Merge hints script | `print_fnd_assurance_merge_hints.sh` | Read-only PR list + playbook |
| **B29-10** | Index + banner **10–29** | Slice tables + optional runner | Batch 29 documented |

## Batch 30 lane (agent-owned) — `cursor/fnd-assurance-batch30-2916`

| # | Slice | Workflow / harness | Done when |
| --- | --- | --- | --- |
| **B30-1** | FND-121 schema joint guard | `fnd_offline_oracle_schema_guard.py` + fnd121 smoke | 118–121 shared helper |
| **B30-2** | FND-116 SQL meta-smoke | `test_fnd116_disposable_sql_pairing_meta_smoke.py` | Both disposable cases in workflow |
| **B30-3** | FND-086 SHA parity | `test_fnd086_gops18_template_shadow_sha_parity.py` | Template ↔ runner SHA |
| **B30-4** | FND-115 diagrams catalog | `fnd-115-diagrams-workbench-mock` | Manual dispatch |
| **B30-5** | FND-122 workflow path ratchet | `test_fnd122_operational_plan_workflow_paths_ratchet.py` | JSON ⊆ workflow glob |
| **B30-6** | Full runner UTC stamps | `run_optional_agent_slices.sh` `log_section` | Step summary timestamps |
| **B30-7** | Merge hints ratchet | `test_fnd_assurance_merge_hints.py` | `clear_stack` cited |
| **B30-8** | FND-110 live catalog workflow | `fnd110-live-supersession-catalog.yml` | workflow_dispatch only |
| **B30-9** | Trunk hygiene note | Merge playbook + this queue | Stale batch PR close guidance |
| **B30-10** | Index + banner **10–30** | Slice tables + optional runner | Batch 30 documented |

### Trunk hygiene after assurance batch merges

1. Merge the lowest-numbered open assurance PR still based on `master` when pins are non-overlapping; otherwise cherry-pick missing commits onto one branch.
2. Run `bash scripts/assurance/print_fnd_assurance_merge_hints.sh` and close superseded `cursor/fnd-assurance-batch*-2916` PRs once `master` contains the same harness pins.
3. Set **Current head** to the next batch branch before starting implementation.
4. Prefer one PR per batch to `master` — avoid deep GitHub stacks for agent batches.
5. **Close-out:** After each merge, run `bash scripts/assurance/print_fnd_assurance_merge_hints.sh --json` and close or comment on open PR numbers superseded by `master` (record in your release note or assurance thread).

## Batch 31 lane (agent-owned) — `cursor/fnd-assurance-batch31-2916`

| # | Slice | Workflow / harness | Done when |
| --- | --- | --- | --- |
| **B31-1** | FND-122 schema helper | `FND122_OFFLINE_ORACLE_PATHS` + joint guard | Five JSON fixtures guarded |
| **B31-2** | FND-110 catalog smoke | `test_fnd110_live_catalog_workflow_smoke.py` | workflow_dispatch doc pointers |
| **B31-3** | FND-086 new-path SHA | Extended template/runner parity test | `ef0bdc7…` in runner |
| **B31-4** | PR smoke UTC stamps | `log_section` in PR smoke runner | Matches full runner |
| **B31-5** | FND-115 matrix ratchet | Catalog ↔ `pr-fnd115` matrix | All nine tags in catalog |
| **B31-6** | Focused SQL floor | `test_focused_api_sql_cases_count_ratchet.py` | ≥48 case lines |
| **B31-7** | Merge hints `--json` | `print_fnd_assurance_merge_hints.sh` | Automation-friendly output |
| **B31-8** | Owner runway doc | **Suggested order** below | No new product mounts |
| **B31-9** | Close-out step | Trunk hygiene §5 | Post-merge PR cleanup |
| **B31-10** | Index + banner **10–31** | Slice tables + optional runner | Batch 31 documented |

## Batch 32 lane (agent-owned) — `cursor/fnd-assurance-batch32-2916`

| # | Slice | Workflow / harness | Done when |
| --- | --- | --- | --- |
| **B32-1** | Queue + index batch 32 | `CRITICAL_QUEUE` + `FND_ASSURANCE_AGENT_SLICES` | Current head + lane table |
| **B32-2** | FND-122 offline paths | `fnd122-offline-assurance.yml` | Guard scripts in `paths` + joint smoke in job |
| **B32-3** | FND-122 schema dedupe | `test_fnd122_rollback_honesty_smoke.py` | Uses shared `assert_supported_schema` |
| **B32-4** | FND-086 template pins | Pilot template smoke | new-path SHA in stdout |
| **B32-5** | FND-115 `--list-tags` | `run_fnd115_workbench_contradiction_e2e.sh` | Ratchet vs PR matrix |
| **B32-6** | PR smoke leg order doc | `FND_ASSURANCE_AGENT_SLICES.md` | Pre-push section |
| **B32-7** | Merge hints workflow | `fnd-assurance-merge-hints.yml` | workflow_dispatch |
| **B32-8** | PR optional path sweep | `test_optional_pr_smoke_paths_ratchet.py` | `scripts/tests/test_*.py` glob |
| **B32-9** | FND-122 offline path ratchet | `test_fnd122_offline_assurance_workflow_paths_ratchet.py` | Workflow lists guards |
| **B32-10** | Index + banner **10–32** | Optional runners | Batch 32 documented |

## Suggested order for the next agent batch

**Engineering (agent):** Pause large new FND harness mounts unless a backlog row explicitly reopens scope. Prefer targeted ratchets, workflow `paths`, and doc index updates.

**Do not schedule as Cursor engineering:** **FND-108** until **G-OPS-21**; assessment GTM cohort rows **M-90 / M-44 / M-91 / M-92**; V1.1 assurance **G-REAL-05 / G-ASSURANCE-02**; **FND-111 4c** delivery infra.

## GTM gates (not engineering batches)

| Backlog | Role |
| --- | --- |
| **G-OPS-18** | Isolated incremental reuse / FND-086 **1d** |
| **G-OPS-21** | Historical retention — **FND-108** **2b**, FND-096 remainder |
| **G-OPS-22** | ENUM001 promotion |
| **G-OPS-02** | Process restart proof |
| **G-OPS-15** | Related retention / enablement |