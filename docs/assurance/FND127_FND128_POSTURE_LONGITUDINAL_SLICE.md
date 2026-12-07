# FND-127 / FND-128 offline posture longitudinal slice

**Scope:** Pure deterioration helpers and shadow materiality evaluation only. No production alerting, customer notices, or projection digest changes.

## FND-127

`ArchLucid.Core.InfraEvidence.SecureNowPostureDeterioration` computes evidence-bound absolute exposure, accepted-baseline delta, rolling-window net change, change-per-day, observed span above baseline, and newly exposed asset identities. `SecureNowPostureTrend` delegates to this helper without altering comparison semantics.

## FND-128

`ArchLucid.Application.Governance.PostureLongitudinalMateriality` centralizes optional rolling-window, rate, and persistence thresholds for `PostureAlertPreview`. `SecureNowPostureAlertHandoff` binds trend outputs into the shadow observation. Suppression, duplicate pinning, critical escalation, and recovery hysteresis remain in `PostureAlertPreview`.

## Verification

```bash
export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.Core.Tests/ArchLucid.Core.Tests.csproj -c Release --filter "FullyQualifiedName~SecureNowPostureDeteriorationTests"
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release --filter "FullyQualifiedName~SecureNowPostureTrendTests|FullyQualifiedName~PostureLongitudinalMaterialityTests|FullyQualifiedName~SecureNowPostureAlertHandoffTests|FullyQualifiedName~Fnd129SecureNowPostureReplayTests"
```