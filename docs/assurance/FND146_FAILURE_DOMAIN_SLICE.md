# FND-146 — failure-domain independence (engineering slice 1)

**Status:** In progress (2026-12-09). **Backlog:** `ACTIVE_TECHNICAL_BACKLOG.md` **FND-146**.

## Delivered in slice 1

- `FailureDomainIndependenceAdvisoryService` over internal `FailureDomainIndependence.InspectRecordedGraph`.
- API: `GET /v1/runs/{runId}/failure-domain-independence?primaryNodeId=&standbyNodeId=` (advisory; `authorizesExecution` false).
- Regressions: `FailureDomainIndependenceAdvisoryServiceTests`.

## Explicitly not claimed

- AND/OR quorum, conditional activation, or KeyManagement/Region graph projection beyond recorded DNS/identity edges.
- SecureNow snapshot route without sealed architecture run pin.

## Next slices (ordered)

1. Custom `required` dependency class sets and pairwise route comparison beyond DNS+identity inspect.
2. Hypothesis vs confirmed provenance labeling on shared dependency receipts.