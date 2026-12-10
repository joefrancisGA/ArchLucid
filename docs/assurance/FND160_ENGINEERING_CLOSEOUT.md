# FND-160 engineering closeout — exposure severity honesty

**Status:** Engineering **closed** for the delivered contract and projector slice (2026-12-10). Group adaptive-investigation context: [FND-158 through FND-161 engineering closeout](FND158_FND161_ENGINEERING_CLOSEOUT.md).

## Requirement

FND-160 preserves honesty when investigation is budget- or search-limited: separate **verified** severity from evidence-supported **plausible** bounds, record coverage and limit flags, and require authorized human escalation when critical exposure is plausible but not fully verified. The contract does not authorize suppressing unresolved critical exposure.

## Shipped

| Area | Evidence |
| --- | --- |
| Honesty record | `ArchLucid.Contracts/InfraEvidence/ExposureSeverityHonesty.cs` — `VerifiedSeverity`, `MaximumPlausibleSeverity`, `ExposureConfidenceBand`, `CoverageComplete`, `BudgetOrSearchLimited`, `RequiresAuthorizedHumanEscalation`, optional `DeferredWorkSummary` |
| Confidence bands | `Verified`, `BoundedPlausible`, `Inconclusive` |
| Projector | `ArchLucid.Application/InfraEvidence/SecureNowArchitect/ExposureSeverityHonestyProjector.cs` — conservative band from verified severity, plausible maximum, coverage completeness, and budget/search limits |
| Verified band | `ExposureConfidenceBand.Verified` only when defined verified severity exists, coverage is complete, and work is not budget/search limited |
| Bounded plausible | When not verified-and-complete and maximum plausible severity is **Critical** or **Error**, band is **BoundedPlausible** (not presented as fully confirmed) |
| Escalation | `RequiresAuthorizedHumanEscalation` when maximum plausible is **Critical** and either verification is incomplete or verified severity is below **Critical** |
| CI lane | `.github/workflows/fnd158-161-adaptive-investigation.yml` includes `ExposureSeverityHonestyProjectorTests` |

## Projector rules (observed behavior)

- Invalid or undefined `maximumPlausibleSeverity` throws `ArgumentException`.
- `verifiedAndComplete` = defined verified severity ∧ `coverageComplete` ∧ ¬`budgetOrSearchLimited`.
- Otherwise, high plausible severities (**Critical**, **Error**) map to **BoundedPlausible**; lower plausible severities map to **Inconclusive**.
- Escalation is independent of band labeling for critical plausible exposure that is not fully verified at critical.

## Verification

```bash
export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj \
  --filter 'FullyQualifiedName~ExposureSeverityHonestyProjector'
```

| Test | Asserted behavior |
| --- | --- |
| `Project_marks_verified_only_when_coverage_complete_and_not_budget_limited` | Critical verified with complete coverage and no limits → **Verified**, no escalation |
| `Project_escalates_when_critical_plausible_but_unverified_after_budget_exhaustion` | Null verified, critical plausible, incomplete coverage, budget limited → **BoundedPlausible**, escalation, `BudgetOrSearchLimited` |

Optional group slice smoke (unchanged):

```bash
python3 scripts/tests/test_fnd158_161_adaptive_closeout_smoke.py -v
```

## Out of scope (long-form intent)

- Surfacing `ExposureSeverityHonesty` on all finding, rank, remediation, and export paths (group closeout and product receipts track separately).
- Wiring the projector into every SecureNow architect pipeline stage beyond the delivered contract and static projector.
- FND-158 scheduler, FND-159 budget bridge, FND-161 adequacy mapper, and FND-162 receipt producers (separate per-id closeouts).
- Hosted multi-resource worker orchestration and full Azure ingestion job orchestration.

## Test Aspects

Systematic review ledger rows **ASPECTS-55731** (projector) and **ASPECTS-55751** (contract) at integration baseline on master.