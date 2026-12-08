# FND-137 — engineering slice (in progress)

**Status:** Partial delivery on trunk branch `cursor/fnd-137-revalidation-index-7751`. Read-only change-driven **selection** for conditional risk acceptances; no waiver mutation, suppression, publisher, or customer notices.

## Shipped in this slice

| Component | Role |
| --- | --- |
| `ConditionalRiskAcceptanceRevalidationSelector` | Core predicate (public API) |
| `ConditionalRiskAcceptanceRevalidationBindingMapper` | Recorded basis → binding |
| `IConditionalRiskAcceptanceRevalidationIndexStore` | SQL migration **456** + in-memory fallback |
| `SqlConditionalRiskAcceptanceRevalidationIndexStore` | Durable per-project bindings + reverse keys |
| `ConditionalRiskAcceptanceRevalidationCoordinator` | Expand → index → select → `Guid` (async) |
| `ConditionalRiskAcceptanceInventoryChangeAdapter` | Inventory diff → `ChangeSet` |
| `ConditionalRiskAcceptanceRevalidationIndexSynchronizer` | Rebuild index from active exceptions + SQL approval reader |
| `ConditionalRiskAcceptanceRevalidationInventoryListener` | Sync index, then post–inventory-materialize selection (log-only) |
| `ConditionalRiskAcceptanceFindingChangeAdapter` | Finding touches → `ChangeSet` |
| `IRiskExceptionConditionalApprovalReader` wiring | SQL repository cast + in-memory no-op |
| `PassThroughConditionalRiskAcceptanceRevalidationChangeExpander` | Placeholder for FND-083 graph expansion |
| Tests | `ConditionalRiskAcceptanceRevalidationIndexTests` + existing offline slice tests |

## Not closed (remainder for FND-137 row)

- SQL-key–driven narrow in database (today: list bindings + in-memory narrow in coordinator)
- FND-083 dependency-graph expander (transitive touch propagation)
- Finding / policy `ChangeSet` producers beyond inventory resource/surface keys
- Index sync on authorized approval append (blocked on publisher principal)
- Hand-off to FND-138 validity evaluation and product receipts
- FND-140 incremental vs full equivalence proof on product pipelines
- Workflow + engineering closeout removing active backlog row

## Verification

```bash
export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~ConditionalRiskAcceptance'
```