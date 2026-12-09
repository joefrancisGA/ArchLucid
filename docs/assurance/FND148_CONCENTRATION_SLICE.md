# FND-148 — dependency concentration (engineering slice 1)

**Status:** In progress (2026-12-09). **Backlog:** `ACTIVE_TECHNICAL_BACKLOG.md` **FND-148**.

## Delivered in slice 1

- `OperationalDependencyConcentrationAdvisoryService` wrapping internal `OperationalDependencyConcentration.Assess`.
- API: `POST /v1/runs/{runId}/operational-dependency-concentration/preview` with explicit scenario + contingencies (advisory).
- Regressions: `OperationalDependencyConcentrationAdvisoryServiceTests`.

## Explicitly not claimed

- Automatic scenario projection from mounted operational dependency graphs.
- Privilege concentration or second-order risk gates (**FND-147** / **FND-149**).

## Delivered in slice 2

- `OperationalDependencyConcentrationGraphScenarioBuilder` — projects sealed `OperationalDependencyGraph` into bounded N-1 contingencies (critical fan-in dependencies).
- `GET …/operational-dependency-concentration/graph-preview` returns preview + `completenessGaps` (`partial_collection`, `permission_gap`, `no_critical_dependency_edges`, …).

## Delivered in slice 3

- `GET /v1/infra-evidence/snapshots/{snapshotId}/operational-dependency-concentration/graph-preview` on inventory graphs (optional `declarationRunId` / `declarationGraphId`).

## Next slices (ordered)

1. Custom contingency budgets and explicit N-2 pair selection on graph preview.
2. Privilege concentration coupling (**FND-150**).