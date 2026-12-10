# FND-147 — second-order delta analysis (engineering slice 1)

**Status:** In progress (2026-12-09). **Backlog:** `ACTIVE_TECHNICAL_BACKLOG.md` **FND-147**.

## Delivered in slice 1

- Portfolio compare surfaces **`secondOrderAdvisoryGaps`** when optional `failureDomainNodePairs` name shared DNS/identity failure domains on the sealed run graph (advisory only).

## Explicitly not claimed

- Full attack-path delta, privilege concentration, or incremental invalidation pipeline.
- Live customer mutation or rollout authorization.

## Delivered in slice 2

- Verified **shared-module** portfolio compare preferences auto-enable **recorded-graph concentration preview** when callers omit FND-148 flags.
- Compare **`advisoryGaps`** include **`shared_module_rollout_concentration_risk`** / **`shared_module_rollout_concentration_unavailable`** when concentration tokens apply.

## Delivered in slice 3

- **`SecondOrderRiskArchitectureRunReceiptExportMapper`** emits `fnd147-second-order-architecture-run-export` canonical JSON with offline harness parity (`mappedPredictionGate`, delta claim lists).
- `evaluate_second_order_risk.py validate-export` validates pinned architecture-run exports (distinct from synthetic `compare`).

## Delivered in slice 4

- Second-order receipts emit **`attack_path_incremental:invalidated|retained|unresolved:*`** when recommended option narrows correlated attack-path scope.
- Export parity maps incremental tokens onto harness **`deltaRetained`** / **`deltaRemoved`** / **`deltaUnresolved`**; advisory **`second_order_attack_path_incremental_invalidation`**.

## Delivered in slice 5

- Review API **`GET/POST …/second-order-risk-assurance-receipt/offline-export`** returns canonical `fnd147-second-order-architecture-run-export` JSON (`releaseSha` query required).
- Stdin CLI **`scripts/assurance/fnd147-second-order-offline-export/`** maps saved receipt JSON to the same export envelope for offline `validate-export`.

## Delivered in slice 6

- Hop-level **`attack_path_hop_invalidation:{resourceId}:{pathId}`** when recommended portfolio actions drop peer resource targets on incrementally invalidated attack paths.
- Evidence gap **`portfolio_recommended_action_resources_unmapped`** when the recommended option binds no `targetCloudResourceId` rows.

## Delivered in slice 7

- Bounded **`portfolio_dependency_edge_invalidation:{dependent}:{dependency}`** on second-order receipts when the operational dependency graph couples peer-dropped cloud resources to resources still in the recommended action scope (GUID node ids).
- Evidence gap **`portfolio_dependency_edge_unmapped_for_dropped_resources`** when dropped targets never appear on recorded edges.

## Delivered in slice 8

- Owner-authorized run export annex: set **`ArchLucid:Assurance:RunExport:AllowFnd147SecondOrderOfflineExport`** and call run ZIP export with **`includeFnd147SecondOrderOfflineExport=true`** and **`releaseSha`** to embed **`assurance/fnd147-second-order-architecture-run-export.json`** (canonical offline harness export).

## Delivered in slice 9

- Graph node binding for cloud resources via raw GUID node ids and **`inventory:{guid}`** inventory joiner ids.
- Bounded **`portfolio_dependency_edge_invalidation_transitive:{from}:{to}`** when multi-hop traced dependencies reach scoped or coupled nodes beyond the direct dropped dependent edge.
- Evidence gap **`portfolio_dependency_graph_resource_unmapped`** when dropped `targetCloudResourceId` values do not resolve to any graph node.

## Delivered in slice 10

- Blob-push run export parity: `POST …/export/push` accepts `includeFnd147SecondOrderOfflineExport`, `releaseSha`, and optional `product` on the request body; outbox worker builds the same assurance annex into the pushed ZIP when owner config remains enabled.

## Delivered in slice 12

- Offline `validate-export` counterfactual parity for `attack_path_counterfactual:*` tokens (FND-150 slice 12 harness enforcement).

## Delivered in slice 13

- Offline `validate-export` parity for portfolio invalidation advisory tokens: `attack_path_hop_invalidation:*`, `portfolio_dependency_edge_invalidation:*`, and `portfolio_dependency_edge_invalidation_transitive:*` against harness **`deltaIntroduced`** (`hop_invalidation/*`, `dependency_edge_invalidation/*`, `dependency_edge_invalidation_transitive/*`).

## Delivered in slice 14

- Offline `validate-export` parity for slice-1 `shared_failure_domain:*` export mapping (`shared/*` on **`deltaIntroduced`**); concentration and privilege receipt families enforced via FND-150 slice 14.

## Next slices (ordered)

1. (none in this doc — continue other program slices per parent backlog).