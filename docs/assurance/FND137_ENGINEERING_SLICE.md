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
| `ConditionalRiskAcceptanceRevalidationListener` | Inventory + finding hooks; sync index; log-only selection |
| `OperationalDependencyConditionalRiskAcceptanceChangeExpander` | FND-117 graph touch expansion on inventory materialize |
| `FindingDispositionService` hook | `IConditionalRiskAcceptanceRevalidationFindingListener` after audit append |
| `ConditionalRiskAcceptanceCurrentPolicyRevisionResolver` | Policy-pack pin hash hex on every selection |
| `IConditionalRiskAcceptanceRevalidationPolicyListener` | Assignment enable/disable → drift selection |
| `ListBindingsForTouchesAsync` | SQL keys + in-memory narrow when policy/clock/lineage inert |
| `ConditionalRiskAcceptanceFindingChangeAdapter` | Finding touches → `ChangeSet` |
| `IRiskExceptionConditionalApprovalReader` wiring | SQL repository cast + in-memory no-op |
| `IRiskExceptionConditionalApprovalRecordedListener` | FND-136 publisher seam → incremental index refresh |
| `RiskExceptionConditionalApprovalRecordedPublisher` | Callable handoff after trusted durable append (not runtime ArchLucidApp INSERT) |
| `IConditionalRiskAcceptanceRevalidationIndexMaintainer` | Incremental index projector hook for FND-136 publisher |
| `ConditionalRiskAcceptanceApprovedConditionsMapper` | Maps recorded basis + `rule:` policy limits into FND-138 approved conditions |
| `ConditionalRiskAcceptanceRevalidationPostSelectionEvaluator` | FND-138 validity + FND-139 preview from recorded basis via observed evidence producer |
| `FindingReviewTrailAppendService` hook | Approve / reject / override / escalate → finding touch selection |
| Policy pack publish / assign / archive | Workflow facade → policy pin selection |
| Run findings severity | `ConditionalRiskAcceptanceRunFindingsSeverityTouchNotifier` after sealed snapshot vs prior committed run |
| Risk exception revoke / renew | `RiskExceptionService` → index maintainer remove / refresh |
| Policy pin dedupe | `ConditionalRiskAcceptanceRevalidationPolicyPinState` skips unchanged pin hash |
| Observed evidence | `ConditionalRiskAcceptanceObservedEvidenceProducer` + live inspect (`riskScore`/`risk` in typed payload when present, else severity); graph neighborhood; audit eval via active assessment snapshot + catalog control number or GUID |
| Severity ingest | New findings at Warning+ on sealed snapshot diff |
| Audit control evaluation | `AuditControlEvaluationService` scoped persist paths → control touch selection (GUID + catalog control number) |
| Clock checkpoint | `IConditionalRiskAcceptanceRevalidationClockListener` + tenant sweep before waiver expiry mark (`ListActive` path) |
| CI | `.github/workflows/fnd137-revalidation-selection.yml` |
| Tests | `ConditionalRiskAcceptance*` (incl. revalidation **listener** orchestration), publisher integration, backlog/closeout smokes + offline slice tests |

## Not closed (remainder for FND-137 row)

- FND-136 trusted publisher must invoke `IRiskExceptionConditionalApprovalRecordedListener` after durable append (listener shipped; SQL writer still test-only)
- FND-138 numeric material risk beyond finding-inspect severity mapping (no active assessment/snapshot → no control observations)
- FND-140 incremental vs full equivalence proof on product pipelines
- Workflow + engineering closeout removing active backlog row

## Verification

```bash
export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~ConditionalRiskAcceptance|FullyQualifiedName~RiskExceptionConditionalApprovalRecordedPublisher'
python3 -m unittest scripts.tests.test_fnd137_slice_smoke scripts.tests.test_fnd137_closeout_doc_smoke scripts.tests.test_fnd137_active_backlog_smoke scripts.tests.test_fnd137_composition_smoke scripts.ci.tests.test_evaluate_conditional_risk_acceptance -v
```