# FND-146 — failure-domain independence (engineering slice 1)

**Status:** In progress (2026-12-09). **Backlog:** `ACTIVE_TECHNICAL_BACKLOG.md` **FND-146**.

## Delivered in slice 1

- `FailureDomainIndependenceAdvisoryService` over internal `FailureDomainIndependence.InspectRecordedGraph`.
- API: `GET /v1/runs/{runId}/failure-domain-independence?primaryNodeId=&standbyNodeId=` (advisory; `authorizesExecution` false).
- Regressions: `FailureDomainIndependenceAdvisoryServiceTests`.

## Explicitly not claimed

- AND/OR quorum, conditional activation, or KeyManagement/Region graph projection beyond recorded DNS/identity edges.
- SecureNow snapshot route without sealed architecture run pin.

## Delivered in slice 2

- Optional `requiredClasses` query (comma-separated) with route projection + `FailureDomainIndependence.Compare`.

## Delivered in slice 3

- `FailureDomainSharedDependencyReceipt.provenanceBasis` — `confirmed` when both routes have observed-fact edges to the shared dependency; otherwise `hypothesis`.

## Delivered in slice 4

- `GET /v1/infra-evidence/snapshots/{snapshotId}/failure-domain-independence` over inventory-captured graphs (optional `declarationRunId` / `declarationGraphId` attachment).

## Next slices (ordered)

1. Multi-pair failure-domain batches on inventory snapshot routes (query array).