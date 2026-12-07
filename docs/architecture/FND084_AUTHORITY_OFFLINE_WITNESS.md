> **Scope:** Contributor reference for the offline and read-only Authority graph shadow comparison. This is not rollout, reuse, or early-stop guidance.

# FND-084 offline Authority graph comparison

This implements the first observation-only slice of [the FND-084 design](https://github.com/joefrancisGA/ArchLucid/pull/8360). The offline comparator does not read storage, call providers or approve reuse. It has a separate runtime caller for one explicitly selected durable Azure Authority run.

## Input inventory

[AuthorityPipelineFindingsStage](../../ArchLucid.Application/Runs/Orchestration/Pipeline/Stages/AuthorityPipelineFindingsStage.cs) builds analysis context and materializes pinned evidence. [FindingsOrchestrator](../../ArchLucid.Decisioning/Services/FindingsOrchestrator.cs) stamps that context and runs the policy stage before invoking the engines. The offline comparator takes the graph as presented to the selected engine, not the persisted graph before overlays.

[TopologyAntiPatternFindingEngine](../../ArchLucid.Decisioning/Services/TopologyAntiPatternFindingEngine.cs) filters topology resources, reads compute and data/storage categories, labels and the stored `publicEndpoint` value, and uses directed `CONNECTS_TO` / `DEPENDS_ON` target membership. The engine ignores its analysis-context argument. The comparison still requires the exact scoped context, policy, evidence/lineage and configuration witnesses to agree before evaluating a pair. Those witnesses describe complete, fresh inputs. A caller unable to establish coverage supplies an unverified outcome. The graph and consumer contract are versioned separately from the deployed engine build.

## Comparison

1. Require matching project, run and context identities, validated SHA-256 witness syntax, an accepted projection and engine version, and verified complete input coverage. Refuse unsupported graph schema, invalid IDs, case-colliding IDs, dangling endpoints, nonfinite weights, malformed text, empty node sets, and graphs outside a bounded rehearsal budget.
2. Make private evaluation copies. The candidate fingerprint sorts node and edge rows by exact ID and excludes only the graph snapshot ID and the graph envelope creation time. Neither is read by the selected engine, path analyzer, or merge witness. Exact IDs and graph creation time remain in the evaluation copies. Preserve evidence collection times and all other typed graph content, including warnings, property enumeration, case, labels, direction, weights, provenance, multiplicity and explicit nulls. Unknown derived graph/node/edge contracts are rejected. This typed API is not a parser for arbitrary JSON or future stored schemas.
3. Invoke the real engine separately on each graph in its original order. Compare complete finding envelopes, including severity, evidence refs, related nodes, payloads and traces. Exclude only the random observation ID generated on each invocation for the comparison. Keep duplicate observations. Record both multiset and sequence agreement.
4. Challenge the result with two actual downstream consumers. [DataFlowTrustBoundaryPathAnalyzer](../../ArchLucid.Decisioning/Analysis/DataFlowTrustBoundaryPathAnalyzer.cs) provides an independent order-sensitive path witness, including selected path node IDs. [FindingsSnapshotAuthorityMerger](../../ArchLucid.Decisioning/Services/FindingsSnapshotAuthorityMerger.cs) runs on two new in-memory snapshots to detect observable differences in retained finding order. Neither modifies inputs or runs a production gate. Curation and publication are not simulated or claimed equivalent.
5. Report an offline typed observation. A matching candidate digest alone is never sufficient. Even an equivalent observation applies only to this reviewed comparison and neither advances nor replaces a checkpoint. Output IDs, authorized evidence or results may not be copied or rebound using the comparator.

## Evidence and integration boundary

The [focused regressions](../../ArchLucid.Application.Tests/Analysis/AuthorityTopologyOfflineComparisonTests.cs) include a nonempty harmless reordering and two negative controls where candidate fingerprints match but equivalence is denied. One swaps the input order of emitted observations and changes the merged output sequence. The other swaps two equal-hop diamond edges and changes the actual evidence path.

Once [FND-083](https://github.com/joefrancisGA/ArchLucid/pull/8358) lands, a separate change can resolve authorized pairs, verify their exact checkpoint bindings, and record shadow observations without affecting execution. This slice does not implement early stopping, roll out flags, register SecureNow comparisons, change APIs or data contracts, or start a shadow run.

### Read-only shadow adapter prototype

[AuthorityTopologyShadowAdapter](../../ArchLucid.Application/Analysis/Offline/AuthorityTopologyShadowAdapter.cs) uses the existing scoped run, graph and checkpoint read ports. It requires the current unsealed same-project run, verifies the header's stored policy/evidence pin JSON against its SHA-256 commitments, and checks the prepared policy IDs and evidence references against those pinned rows. The scoped graph must match the run, context and graph identifiers and its context node must carry the same pinned fingerprints. Provenance, completeness and resolved effective policy still come from the trusted rehearsal caller. The prototype neither establishes caller permission nor discovers coverage on its own.

On each private graph copy, it uses the same evidence materializer, context stamp and policy expectation stamp as findings preparation. It re-reads the exact active context and graph bindings before the second load and again after comparison. If a checkpoint is missing, a fence/version changed, its output was replaced, or the run was sealed, the adapter discards the observation and returns inconclusive. No result, including a fingerprint match, can approve reuse. This repeated-read check is not a publication transaction or a replacement for fencing.

The same-generation observation is still available. The cross-generation observation additionally uses the [scoped migration-440 history reader](../../ArchLucid.Persistence/Orchestration/AnalysisRecovery/SqlAnalysisRecoveryRepository.AuthorityHistory.cs) to verify the active graph against its immediate successful predecessor. It requires distinct graph IDs and input versions, adjacent fences and attempts, an unsealed run, the first successful context generation, and both exact graph artifacts in the same authorized run, project and context. This deliberately excludes skipped attempts, changed context, missing history or graph artifacts, and legacy opaque result references. Both bindings are rechecked before returning the observation. The v2 projection permits graph envelope timestamps to differ across a rebuild, but evidence times and lineage still have to match.

The [disposable SQL Server lineage regression](https://github.com/joefrancisGA/ArchLucid/actions/runs/46106121653) executed one test with no skips and passed. It verifies the adjacent successful predecessor, current and unsealed anchors, the first context generation, and scope boundaries. It does not establish a deployed shadow run.

### Runtime shadow for one selected run

In an isolated SQL-backed rehearsal, select an authorized durable Authority run by its exact GUID in `AnalysisExecution:AuthorityTopologyShadowRunId`. An absent, invalid or different ID is off. Use the existing dependency-aware Authority recovery with graph enforcement off. Inline execution and hydrated findings never invoke the observer. The run must have a verified, immediately preceding graph generation under the same first context fence.

The [runtime caller](../../ArchLucid.Application/Analysis/Offline/AuthorityTopologyRuntimeShadow.cs) starts only after the normal findings checkpoint commits and before publication. It uses the already-resolved findings context and explicitly recorded complete Azure resource coverage for the exact pinned, fresh package. A missing report, unsupported provider or coverage gap remains inconclusive. It resolves the effective policy through the same scoped governance loader, restores the committed policy pins, and requires the independently prepared current graph to match the actual runtime graph's identity, contents and original node and edge order. The graph envelope timestamp, which the consumer does not read, is ignored. An active-graph mismatch, graph warning or checkpoint move cannot produce an equivalence claim.

There is a one-second observation deadline and the worker skips observations with less than six seconds left in the original run budget. No background work is detached from its scope. Event `8401` records only projection and engine versions, outcome, reason, and elapsed time. It does not log observation fingerprints, findings, evidence, or exception details. A shadow result cannot change a graph, suppress a recompute, bypass finalization, or approve publication.

Use the [focused workflow](../../.github/workflows/fnd084-authority-lineage-sql.yml) for the disposable SQL lineage regression and scoped Authority engine, observer and recovery tests. A deployed worker still needs a positive adjacent-rebuild case, changed path/output controls, incomplete evidence and concurrent replacement controls. Compare ordinary checkpoint versions, publish order and results with observation off and on. No early stop or rollout is established by the isolated tests. Any early stop belongs to a separate reviewed change for just this consumer edge. SecureNow and the other Authority engines continue ordinary recomputation.

## Verified engineering closeout

**Status (2026-12-05):** The deliverable engineering scope for **FND-084** is **closed**. Shipped on `master`: offline comparator, read-only shadow adapter, optional single-run runtime observer, and focused tests/workflows — all with graph enforcement and invalidation early-stop **disabled**.

**Active technical backlog:** Row **FND-084** is removed from [ACTIVE_TECHNICAL_BACKLOG.md](../ACTIVE_TECHNICAL_BACKLOG.md). Further work is owner/GTM only under **[G-OPS-19](../go-to-market/GTM_BACKLOG.md)** (deployed observation, enforcement decision, authorization for any new engineering batch). Batch context: [FND075_076_084_086_ENGINEERING_CLOSEOUT.md](../assurance/FND075_076_084_086_ENGINEERING_CLOSEOUT.md).

**Verification (engineering, not deployment proof):**

- Application: `AuthorityTopologyOfflineComparisonTests`, `AuthorityTopologyShadowAdapterTests`, related Authority recovery/shadow tests
- Workflows: [fnd084-authority-lineage-sql.yml](../../.github/workflows/fnd084-authority-lineage-sql.yml), [pr-arc-release-evidence.yml](../../.github/workflows/pr-arc-release-evidence.yml) (comparison suite on API Release build)

Pin hosted run URL, checkout SHA, and artifacts in [RELEASE_BLOCKERS](../runbooks/RELEASE_BLOCKERS.md) when closing release-blocker rows; do not treat compile-failed or skipped jobs as pass.
