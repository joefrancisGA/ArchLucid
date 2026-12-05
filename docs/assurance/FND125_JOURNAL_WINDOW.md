# FND-125 normalized journal window

This read-only seam assembles and verifies a bounded contiguous sequence from the FND-124 journal. It preserves distinct transitions and their evidence, ignores duplicate diff deliveries, and rejects mismatched scope, a missing interval, unknown coverage, stale evidence and truncated pages. Identity, routing, deletion, policy and other changes that cannot be proved local still require wider analysis.

A valid window is not authority to reuse an earlier result. The production coordinator must validate the predecessor completion receipt, bind the verified window and resulting plan to the durable execution checkpoint, and use full recomputation whenever semantic equivalence has not been shown. Complete changed evidence can be fully recalculated. Incomplete target evidence must not become a definitive outcome.

After the FND-124 SQL gate, the versioned SecureNow coordinator uses the persisted ordered journal as an additional proof for the existing unchanged-inventory fast path. It pins the bound receipt in the durable plan, checks it again before publishing a reused result, and still requires the existing exact predecessor and inventory-equivalence checks.

This slice does not expand reuse to changed inventory. Complete changed or unverified journal evidence takes the full scoped path. An incomplete target still cannot produce a definitive result. Promoting change-specific selective execution requires [independent full-reference equivalence](FND086_INCREMENTAL_EQUIVALENCE.md) for every affected stage, not just reachable-path coverage. No new provider access, external event source, or cloud mutation.

## Verified engineering closeout (unchanged-inventory slice)

**Status:** The read-only window (`SecureNowReassessmentJournalWindow`), durable plan pinning, pre-publish re-confirmation, and versioned coordinator path for **empty diff + confirmed unchanged journal receipt** are on `master`. Coalesced-change and missing-lineage regressions for related guards are covered under [FND-086 § FND-125](FND086_INCREMENTAL_EQUIVALENCE.md#fnd-125-coalesced-changes-and-missing-lineage).

**Enforcement:**

- Application unit suite: [SecureNowReassessmentJournalWindowTests](../../ArchLucid.Application.Tests/InfraEvidence/SecureNowReassessmentJournalWindowTests.cs)
- Coordinator binding: [AzureInventorySnapshotPostMaterializeCoordinator.cs](../../ArchLucid.Application/InfraEvidence/AzureInventorySnapshotPostMaterializeCoordinator.cs) (`journal_unchanged_lineage_unverified`, `journal_changed_during_execution`)
- CI: [fnd125-journal-window.yml](../../.github/workflows/fnd125-journal-window.yml)

**Not closed by this slice:** live Event Grid/Event Hubs ingestion (FND-124), selective reassessment for **changed** inventory (full FND-125 row), or hosted journal coalescing on a deployment — those remain backlog / GTM observation work. See [FND-075/076/084/086 engineering closeout](FND075_076_084_086_ENGINEERING_CLOSEOUT.md).

## Versioned coordinator shadow for one observed relationship removal

The versioned coordinator may compare **one** nominated target after fresh full recomputation and receipt construction, before the authoritative job receipt is assigned. The default is off. For a controlled rehearsal, set `ArchLucid:SecureNowArchitect:Neighborhood:RelationshipRemovalShadowSnapshotId` to the exact target snapshot ID. The ordinary durable/graph configuration and full recomputation remain unchanged. A sufficiently complete baseline must already have a successful receipt from the same path configuration. No shadow result creates or updates a path, finding, checkpoint, or reuse receipt, and no shadow result changes whether the full run publishes.

This slice compares only intended reachability for a single observed `CONNECTS_TO` removal. The exact scoped IE-06 journal receipt and capture pair must both match, and an observed prior path must contain the removed relationship. The candidate is computed in memory with the existing neighborhood rules and incorporates unaffected prior projections. The probe validates the full path witness, compares canonical hop evidence (including provenance) and stable fields of findings linked to those paths, and does not compare mutable workflow disposition or other path families. The compared target references for unaffected projections are computed in memory and are never published as observations.

The diagnostic reports `equivalent`, `mismatch`, or `inconclusive` using the `SecureNowRelationshipRemovalShadow` structured log event, without inventory identifiers beyond the snapshot and diff IDs or any evidence payload. An incomplete or capped search, unverified prior or target receipt, or unavailable shadow read is not a pass. The probe has a one-second advisory budget and runs only if the authoritative execution has at least six seconds left. No deployment or automatic promotion is authorized.

### Hosted Worker rehearsal

The existing [Worker rehearsal](../../.github/workflows/pr-securenow-restart-rehearsal.yml) selects two exact FND-125 cases on the pinned PR revision. Each seeds a same-build baseline and a one-relationship removal through the scoped SQL inventory repositories, lets the actual Worker process the atomically admitted capture and build the IE-06 journal, then compares its full receipt and surviving linked finding to a separately admitted full-only control. The second case deliberately changes one predecessor finding title only in the owned disposable catalog. It must see a shadow mismatch while the target result, full plan, and prior published path receipt remain intact. Both cases require an observed shadow event and a successful job receipt. A skipped, queued, or interrupted rehearsal is not verification.
