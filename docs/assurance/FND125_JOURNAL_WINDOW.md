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

**Remainder (not engineering-closed here):** selective neighborhood reuse for changed inventory (FND-086 equivalence gate), multi-diff coalesced chains in production admission, and end-to-end event-triggered selective reassessment (depends on FND-124 transport). FND-126 remains blocked on an evidenced posture producer from this flow.