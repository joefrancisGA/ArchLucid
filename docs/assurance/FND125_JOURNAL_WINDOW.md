# FND-125 normalized journal window

This read-only seam assembles and verifies a bounded contiguous sequence from the FND-124 journal. It preserves distinct transitions and their evidence, ignores duplicate diff deliveries, and rejects mismatched scope, a missing interval, unknown coverage, stale evidence and truncated pages. Identity, routing, deletion, policy and other changes that cannot be proved local still require wider analysis.

A valid window is not authority to reuse an earlier result. The production coordinator must validate the predecessor completion receipt, bind the verified window and resulting plan to the durable execution checkpoint, and use full recomputation whenever semantic equivalence has not been shown. Complete changed evidence can be fully recalculated. Incomplete target evidence must not become a definitive outcome.

After the FND-124 SQL gate, the versioned SecureNow coordinator uses the persisted ordered journal as additional proof for reuse planning: **unchanged** deliveries may carry forward only with empty diff + confirmed lineage; **changed** deliveries pin validated journal receipts to the durable plan and always take the full pipeline until neighborhood selective reuse is independently proved. Coalesced-change and missing-lineage regressions for related guards are covered under [FND-086 § FND-125](FND086_INCREMENTAL_EQUIVALENCE.md#fnd-125-coalesced-changes-and-missing-lineage).

Promoting change-specific selective neighborhood execution requires [independent full-reference equivalence](FND086_INCREMENTAL_EQUIVALENCE.md) for every affected stage, not just reachable-path coverage. No new provider access, external event source, or cloud mutation.

## Verified engineering closeout

**Status:** Journal read/confirm APIs, versioned coordinator binding for **unchanged** and **changed** deliveries, and focused unit/integration tests are on `master`.

| Path | Coordinator outcome |
| --- | --- |
| Empty diff + unchanged journal + lineage | `carry_forward` when dependency inputs agree |
| Empty diff, journal missing/invalid | `full_recompute` (`journal_unchanged_lineage_unverified`) |
| Non-empty diff + valid local journal | `full_recompute` (`changed_inventory_selective_unproven`), journal pinned in plan |
| Non-empty diff + wide journal receipts | `full_recompute` (`journal_whole_scope_required`) |
| Non-empty diff, journal missing/invalid | `full_recompute` (`journal_changed_lineage_unverified`) |

**Enforcement:**

- Window unit suite: [SecureNowReassessmentJournalWindowTests](../../ArchLucid.Application.Tests/InfraEvidence/SecureNowReassessmentJournalWindowTests.cs)
- Coordinator integration: [SecureNowReassessmentJournalCoordinatorTests](../../ArchLucid.Application.Tests/InfraEvidence/SecureNowReassessmentJournalCoordinatorTests.cs)
- Implementation: [SecureNowReassessmentJournalWindow.cs](../../ArchLucid.Application/InfraEvidence/SecureNowReassessmentJournalWindow.cs), [AzureInventorySnapshotPostMaterializeCoordinator.cs](../../ArchLucid.Application/InfraEvidence/AzureInventorySnapshotPostMaterializeCoordinator.cs)
- CI: [fnd125-journal-window.yml](../../.github/workflows/fnd125-journal-window.yml)

**Remainder (not engineering-closed here):** selective neighborhood reuse for changed inventory (FND-086 equivalence gate), multi-diff coalesced chains in production admission, and end-to-end event-triggered selective reassessment (depends on FND-124 transport). FND-126 exact receipt-backed baseline adoption has landed ([#9600](https://github.com/joefrancisGA/ArchLucid/pull/9600)). That uses an existing eligible posture observation and does not establish a new selectively recomputed posture observation.

## Versioned coordinator shadow for one observed relationship removal

The versioned coordinator may compare **one** nominated target after fresh full recomputation and receipt construction, before the authoritative job receipt is assigned. The default is off. For a controlled rehearsal, set `ArchLucid:SecureNowArchitect:Neighborhood:RelationshipRemovalShadowSnapshotId` to the exact target snapshot ID. The ordinary durable/graph configuration and full recomputation remain unchanged. A sufficiently complete baseline must already have a successful receipt from the same path configuration. No shadow result creates or updates a path, finding, checkpoint, or reuse receipt, and no shadow result changes whether the full run publishes.

This slice compares only intended reachability for a single observed `CONNECTS_TO` removal. The exact scoped IE-06 journal receipt and capture pair must both match, and an observed prior path must contain the removed relationship. The candidate is computed in memory with the existing neighborhood rules and incorporates unaffected prior projections. The probe validates the full path witness, compares canonical hop evidence (including provenance) and stable fields of findings linked to those paths, and does not compare mutable workflow disposition or other path families. The compared target references for unaffected projections are computed in memory and are never published as observations.

The diagnostic reports `equivalent`, `mismatch`, or `inconclusive` using the `SecureNowRelationshipRemovalShadow` structured log event, without inventory identifiers beyond the snapshot and diff IDs or any evidence payload. An incomplete or capped search, unverified prior or target receipt, or unavailable shadow read is not a pass. The probe has a one-second advisory budget and runs only if the authoritative execution has at least six seconds left. No deployment or automatic promotion is authorized.

### Hosted Worker rehearsal (not yet verified)

The existing [Worker rehearsal](../../.github/workflows/pr-securenow-restart-rehearsal.yml) selects two exact FND-125 cases on the pinned PR revision. Each seeds a same-build baseline and a one-relationship removal through the scoped SQL inventory repositories, lets the actual Worker process the atomically admitted capture and build the IE-06 journal, then compares its full receipt and surviving linked finding to a separately admitted full-only control. The second case deliberately changes one predecessor finding title only in the owned disposable catalog. It must see a shadow mismatch while the target result, full plan, and prior published path receipt remain intact. Both cases require an observed shadow event and a successful job receipt. A skipped, queued, or interrupted rehearsal is not verification.

### Consecutive changed deliveries through normal admission

The focused disposable-SQL fixture now includes A → B → C with the same inventory at A and C. The actual Worker processes a relationship removal and its later restoration through ordinary durable admission with the optional shadow disabled. It must retain two ordered, scoped IE-06 transitions, bind B as C's predecessor, and take the full recomputation path for both changes. A journal read that omits A → B must reject the lineage rather than interpret the matching endpoints as unchanged.

The hosted case compares the final path witnesses and linked findings with a separately admitted full-only control. It does not enable coalesced or selective execution. The new case requires a passing hosted receipt before this fixture is counted as verified.

### Out-of-order materialization through normal admission

The late-intermediate fixture reserves B's header but leaves it pending while C arrives and completes. C is a changed capture relative to the materialized predecessor A and must publish a fresh full result. B then materializes with an earlier observation time and a different relationship removal. The actual Worker must publish its own scoped full result from A without rewriting C's receipt, finding, or pinned predecessor. The persisted A → B and A → C diffs are not a contiguous A → B → C chain and the coalesced reader must reject that interpretation.

This verifies a known pending intermediate and a nonempty direct diff. It does not claim the Worker can detect an entirely unknown event or an unobservable intermediate change between identical captures. The hosted result is required before counting this case as verified.
