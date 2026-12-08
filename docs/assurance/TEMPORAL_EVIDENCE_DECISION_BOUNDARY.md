> **Scope:** Engineering reference for temporal evidence classification and decision boundaries in ArchLucid and SecureNow.

# Temporal evidence decisions
The typed temporal assessment evaluates already authorized observations in one project snapshot. Collection or ingestion timestamps by themselves never establish continuity. The assessment requires a supported common half-open effective interval, shrunk for clock uncertainty. Missing, ambiguous or foreign observations do not support a conclusion.
The read-only recollection planner returns exact affected requirements, stops at the supplied attempt/time budget and does not collect data. A conclusive unsealed finding explicitly marked with an unresolved temporal hold is rejected by the existing shared finalize-readiness and commit evidence validator. The marker never grants readiness or removes an existing hold. This does not retrofit the evidence producer to legacy runs or prove content that lacks an independently verified time window. No change to default behavior for untouched findings.

## FND-130 inventory snapshot producer slice

`AzureInventorySnapshotTemporalProducer` maps persisted Azure inventory snapshot headers and resource rows into `TemporalObservation` contributors and runs `ScopedSnapshotCoherenceClassifier` at materialize time. Collection windows come from `CapturedUtc` and `DurationMs` when present; legacy rows without UTC capture time classify as unknown (`invalid-collection-window`). Contributors do not claim proven effective validity, event completeness, or source consistency guarantees from header-only data — **Substantiated** coherence requires future live collector attestations (**G-ASSURANCE-42**). `AzureInventorySnapshotMaterializer` records the band and reason on `AzureInventorySnapshotMaterializeResult` for diagnostics only; no SQL schema, HTTP route, or consumer-facing surface changes in this slice.

## FND-131 retained-path slice (engineering closed 2026-12-07)

`RetainedSecurityEvidencePathTemporalProducer` maps persisted hop evidence references into `TemporalPathAssertionBinding` rows and honest snapshot-bound `TemporalObservation` contributors. `TemporalPathEvidence` validates hop/manifest bindings, then delegates to `TemporalAttackPathCompatibilityClassifier` (simultaneous-state semantics for `IntendedReachability` only). `IntendedReachabilityEngine` logs compatibility outcome/reason for the first path in each batch at persist time (diagnostic; not product authority).

Inherited controls, negative dependencies, and resource-lifetime attestations still require an authenticated manifest and observation producer — snapshot hop references alone yield **Unknown** (`missing-ambiguous-or-unproven-validity`). Sequential path kinds stay **unsupported-path-temporal-semantics** without inferring ordering. Owner live producer scope: **G-ASSURANCE-43** per [FND131 engineering closeout](FND131_ENGINEERING_CLOSEOUT.md).

The retained-path review adapter (`TemporalPathConclusionReview`) loads scoped path/hops and applies the adopted adapter through an authorized evidence callback. No automatic finalization hook or live collection is enabled by this closeout.

## FND-132 bounded recollection orchestration (engineering closed 2026-12-07)

`InventorySnapshotTemporalReconciliation` and `RetainedPathTemporalReconciliation` run after FND-130/131 classification when coherence or path compatibility is not substantiated. They build a bounded plan, execute `TemporalRecollectionRunner` against `ITemporalObservationRefreshReader`, and emit `TemporalSnapshotReconciliationReceipt` without mutating sealed snapshot bytes. Default production binding `DecliningTemporalObservationRefreshReader` reports **Unavailable** so budgets exhaust honestly until **G-ASSURANCE-44** live targeted refresh exists. Terminal path hops are prioritized before earlier hops. See [FND132 engineering closeout](FND132_ENGINEERING_CLOSEOUT.md).

## FND-134 decision-grade CSV slice

The committed findings CSV is a read-only derivative. It honors an explicit temporal hold on a finding in the exact authorized, manifest-pinned snapshot, before selecting a representation for export. This also withholds an otherwise independently verified agent row with the same finding identity. Missing and incompatible evidence, including an unrecognized stored hold value, cannot silently appear as a decision-grade finding in this export. Findings with no hold retain the previous export path. The CSV retains its columns and adds a reviewer note only when it withholds decision-grade content for timing. The note does not establish absence of exposure.

The existing sealed snapshot and receipt admission rules are unchanged, and no finding, source receipt, or sealed bytes are rewritten. This slice does not change the inspection API, UI, graph, other exports, or the production evidence producers. Those consumers need the same uncertainty propagated explicitly before FND-134 is closed.

## FND-134 finding inspection slice and FND-135 surface fixture

Both finding inspection projections read the marker only from the exact scoped relational finding record (or its authorized in-memory counterpart). The API adds an optional hold value. Missing information and unsupported timing cannot be presented as verified, and the API does not emit a positive trust label on a held finding. Both the finding detail and evidence trace views replace their conclusion presentation with an insufficient-evidence state. Authorized stored references are still available under a disclosure for human review. An omitted marker does not constitute positive temporal evidence.

The independently specified FND-135 fixture under `tests/assurance/fnd135/finding-conclusion-surfaces.json` covers incompatible intervals, missing evidence, an unsupported marker and the unaffected legacy case. The .NET test checks the actual in-memory inspect reader, response wire projection and CSV stage. The UI test uses the same fixture through the inspect adapter. This fixture is not a live collector or production receipt, and does not replace a SQL or mounted HTTP check. Graph, other exports, and production evidence producers remain outside this slice.

## Graph and decision-grade output follow-up

The review provenance graph reads the run's exact scoped findings snapshot. Held finding nodes retain their lineage and registered identifiers, but their labels and metadata mark the conclusion as requiring review. An unavailable referenced snapshot cannot produce an unrestricted graph. The native ITSM write and inspect-based work-item copy refuse held findings before delivery or copying. The career Markdown semantic-support stamp keeps held rows out of its decision-grade counts and explains the omission. No original record is rewritten.

The separate SecureNow snapshot path report lacks an established binding from its operational path IDs to these authority finding holds. Bulk browser exports and other report formats need their own verified mapping before they can claim this coverage.

## FND-134 bulk browser review exports

Review and quick-decision toolbars reconcile decision-grade CSV and JSON against the existing authorized findings keyset, once per page. The response ties all rows to the exact snapshot and reads the stored marker in the existing select; neither payload hydration nor a per-finding inspect request is needed. Holds or unmatched rows cannot produce a decision-grade export row. A missing projection, wrong run or snapshot, or incomplete pagination blocks the download. Existing checklist and unclassified omissions remain separate. The cross-review governance export is not part of this run-scoped slice.

## FND-134 and FND-135 implementation closeout

**2026-12-04.** The delivered slices below are closed for implementation on `master` (`19bf12beac66ab56dba1266f00966378aef565d2`). The parent items remain open only for the outstanding verification and coverage listed here. A merged change, a synthetic result, or a passing source-level test is not a product or release receipt.

| Item | Delivered | Evidence reviewed |
| --- | --- | --- |
| FND-134 | The shared readiness/commit validator rejects conclusive findings with an unresolved temporal hold ([#9264](https://github.com/joefrancisGA/ArchLucid/pull/9264)). Decision-grade CSV, finding inspection and evidence trace, provenance, native ITSM and work-item copy, Markdown support counts, and run-scoped review and quick-decision bulk CSV/JSON now honor the applicable hold ([#9357](https://github.com/joefrancisGA/ArchLucid/pull/9357), [#9360](https://github.com/joefrancisGA/ArchLucid/pull/9360), [#9372](https://github.com/joefrancisGA/ArchLucid/pull/9372), [#9379](https://github.com/joefrancisGA/ArchLucid/pull/9379)). | Retained local TRX records eight inspection cases (including six CSV regressions and one SQL query-shape case), seven provenance/export cases (three temporal), and three bulk keyset cases. All 18 passed with no skips. The merged PRs also record nine local UI inspection and 28 local bulk browser cases. These are focused local results, not mounted SQL/HTTP proof. |
| FND-135 | The independent reference checks never-coexisting paths, brief genuine overlaps, and delivery gaps and replay ([#8534](https://github.com/joefrancisGA/ArchLucid/pull/8534)). The application case rejects finalization of a phantom path without holding the unaffected control ([#9349](https://github.com/joefrancisGA/ArchLucid/pull/9349)). Shared surface cases and bounded recollection, foreign-snapshot and native-connector negative controls landed with #9360 and #9372. | All 15 [offline reference cases](FND135_TEMPORAL_COHERENCE.md) passed locally using the master-matching suite and reference sources. The [original hosted Python job](https://github.com/joefrancisGA/ArchLucid/actions/runs/46295534529/job/141448542640) executed its 13-case version on the PR merge ref. #9349 records a 36-case combined local focused run, with no skips, not a hosted or live-source receipt. |

**FND-134 local mounted baseline.** On pinned `master` (`af0489c2`) the findings keyset and CSV passed on disposable SQL Server. The API and CSV used the manifest-pinned hold despite newer opposite rows. The CSV withheld the held finding and kept the unaffected finding. Both routes denied a sibling project. See the [local test receipt](evidence/fnd134/af0489c2/mounted-sql-http-receipt.json). The [hosted attempt](https://github.com/joefrancisGA/ArchLucid/actions/runs/47417467686/job/145336899986) failed building the API test project before the mounted test ran. It is not a hosted pass or a behavior failure. The follow-up [mounted receipt](evidence/fnd134/mounted-inspection-governance-receipt.json) verifies both inspection routes and the historical Decision Register binding locally.

**FND-134 engineering row closed (2026-12-07).** Delivered slices and consolidated offline CI are recorded in [FND134 engineering closeout](FND134_ENGINEERING_CLOSEOUT.md). Owner remainder: [verification overview](FND134_VERIFICATION_OVERVIEW.md) and **G-ASSURANCE-27**.

The covered projections do not change historical sealed records.

**FND-135 engineering row closed (2026-12-07).** Offline reference suite, surface fixtures, and graph/export controls are recorded in [FND135 engineering closeout](FND135_ENGINEERING_CLOSEOUT.md). Owner remainder: pinned product receipts and expanded scenarios → **G-ASSURANCE-28**.
