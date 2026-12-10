# FND-161 engineering closeout — analytical run adequacy

**Status:** Engineering **closed** for the delivered slice (2026-12-10). Group context: [FND-158 through FND-161 engineering closeout](FND158_FND161_ENGINEERING_CLOSEOUT.md).

## Intent

Bounded analytical runs must carry a reproducible adequacy witness: evaluation mode (exact vs approximate), how the run stopped, whether required evidence was verified, and whether the run may support a definitive security conclusion. Timeouts, budget exhaustion, approximate search, and incomplete evidence are not proof of safety.

## Shipped (delivered engineering scope)

| Artifact | Role |
| --- | --- |
| `ArchLucid.Contracts/InfraEvidence/AnalyticalRunAdequacy.cs` | Cross-product contract: `InputRevision`, `RulesRevision`, `AnalyticalEvaluationMode`, `AnalyticalStoppingOutcome`, `AllRequiredEvidenceVerified`, `MaySupportDefinitiveSecurityConclusion`. |
| `ArchLucid.Application/Reviews/AnalyticalRunAdequacyMapper.cs` | Maps internal `ReviewWorkReceipt` to `AnalyticalRunAdequacy` (mode and stop enums; forwards evidence and finality flags). |
| `ArchLucid.Application/Reviews/ReviewWorkReceipt.cs` | Source receipt; `CanSupportFinalVerdict` is true only when mode is **Exact**, stop is **Completed**, and all required evidence is verified. |

### Finality rule (enforced in receipt + tests)

- **Approximate** runs, non-**Completed** stops, or runs with unverified required evidence → `MaySupportDefinitiveSecurityConclusion` is **false**.
- Definitive conclusion is allowed only for **exact**, **completed**, **fully verified** runs (mirrors `ReviewWorkReceipt.CanSupportFinalVerdict`).

Stopping outcomes on the contract include `StepLimitReached`; the mapper maps matching `ReviewWorkStop` values by name so step-limit stops can be represented without silently dropping unknown stop reasons.

## Verification

```bash
export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj \
  --filter 'FullyQualifiedName~AnalyticalRunAdequacyMapper'
```

Representative tests: `AnalyticalRunAdequacyMapperTests` (`FromReceipt_never_allows_definitive_conclusion_for_approximate_or_incomplete_runs`, `FromReceipt_allows_definitive_conclusion_only_for_exact_completed_verified_runs`).

Broader adaptive-investigation slice (FND-158–161): see verification block in [FND158_FND161_ENGINEERING_CLOSEOUT.md](FND158_FND161_ENGINEERING_CLOSEOUT.md). CI workflow: `.github/workflows/fnd158-161-adaptive-investigation.yml`.

## Out of scope (unchanged)

- UI/API surfacing of adequacy on all finding, export, and operator paths (group closeout defers product-wide receipt producers).
- Claiming exact completed verified runs on every product surface without per-surface wiring.
- FND-158–160 and FND-162 receipt/orchestration work (separate closeouts and assurance).
- Hosted multi-resource worker orchestration beyond review admission.

## Owner / follow-on

- Wire `AnalyticalRunAdequacy` into exports and operator copy where bounded runs must be explained to buyers.
- Extend mapper tests when new `ReviewWorkStop` values ship with stable contract mapping requirements.