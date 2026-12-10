> **Scope:** Contributor — engineering closeout for FND-153 path feasibility and witness slices 1–5 on `master`.

# FND-153 engineering closeout — attacker path feasibility

**Status:** Engineering **closed** for slices 1–5 (composition, inventory chains, coverage gaps, snapshot search-coverage trace enrichment).

## Shipped

| Slice | Delivered |
| --- | --- |
| **1** | Whole-path composition over FND-152; witness chain; weakest-hop conditional guard; trace-gap handling; `TryGetPathFeasibilityAsync`; `GET /v1/operational-security/paths/{pathId}/attacker-state-path-feasibility?goalNodeId=…` |
| **2** | Projector→validator inventory RBAC `met` chains; `unknown-role-actions` → unknown feasibility with withhold gate |
| **3** | `IncompleteLocalView` trace gap → `unknown` / `coverage` / withhold; FND-156 `coverage: false` linear frames in alignment sweep |
| **4** | Projector emits `incomplete_local_view` when stored path confidence is not `Confirmed` |
| **5** | Snapshot search-coverage detection; trace query appends deduped `incomplete_local_view` from capped `SecurityEvidencePathSearchCoverageRecord` rows |

Shared stack: `AttackerSecurityStatePathFeasibilityValidator`, `AttackerSecurityStateTraceProjector`, `AttackerSecurityStateTraceQueryService`, `AttackerSecurityStateSnapshotSearchCoverage`. All surfaces pin **`AuthorizesExecution: false`** (evidentiary only; no promotion authority on feasibility receipts).

Slice docs: `FND153_SLICE1_PATH_FEASIBILITY.md` through `FND153_SLICE5_SEARCH_COVERAGE_TRACE_GAP.md`.

## Verification (representative)

- `AttackerSecurityStatePathFeasibilityValidatorTests`
- `AttackerSecurityStateTraceProjectorTests` (inventory feasibility, path-confidence coverage gap)
- `AttackerSecurityStateFnd156SeedFrameAlignmentTests`
- `AttackerSecurityStateSnapshotSearchCoverageTests`
- `AttackerSecurityStateTraceQueryServiceTests`
- API: `OperationalSecurityPathsControllerTests.GetAttackerStatePathFeasibility_passes_goal_node_to_query_service`, `AttackerSecurityStateTraceHttpTests` (feasibility route)

Scoped Application.Tests filter (closeout run):

```bash
export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj \
  --filter 'FullyQualifiedName~AttackerSecurityStatePathFeasibility|FullyQualifiedName~PathFeasibility|FullyQualifiedName~Fnd156SeedFrame|FullyQualifiedName~AttackerSecurityStateSnapshotSearchCoverage|FullyQualifiedName~AttackerSecurityStateTraceQueryService|FullyQualifiedName~AttackerSecurityStateTraceProjector'
```

## Owner / follow-on (not claimed closed here)

- Toxic-combination and existing path runners as additional composition inputs ([slice 1](FND153_SLICE1_PATH_FEASIBILITY.md)).
- Alternate feasible paths beyond the evaluated path record ([slices 1–2](FND153_SLICE1_PATH_FEASIBILITY.md)).
- Live path coverage receipts emitting `incomplete_local_view` outside projector hop gaps and stored path confidence ([slice 3](FND153_SLICE3_INCOMPLETE_LOCAL_VIEW.md)).

Authority materialization, bounded reachability, and product pipeline receipts remain under **FND-155**, **FND-154**, and **FND-156** closeouts respectively.