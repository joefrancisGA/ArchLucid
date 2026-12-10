> **Scope:** Contributor — request-scoped bounded reachability incremental reuse.

# FND-154 slice 5 — request-scoped incremental wiring

## Scope delivered

- `AttackerSecurityStateBoundedReachabilityIncrementalContext` registered **scoped** in `InfraEvidenceCompositionModule`.
- Trace query, path inspector, rank list/detail, attack-path report enricher, remediation prioritization, and finding ingest pass the shared context into authority / bounded reachability evaluation.
- Repeated bounded reachability for the same path + budget within one HTTP request can set `PriorExecutionReused`.

## Still open

- Cross-request persistence via analysis-recovery checkpoints (TB-2411 beyond existing `AdaptiveAnalysisDepthPlanner`).
- Per-tenant isolation of incremental slots when batching multiple paths (digest already includes `pathId`).

## Verification

- `AttackerSecurityStateTraceQueryServiceTests`
- `AttackerSecurityStateBoundedReachabilitySearcherTests`