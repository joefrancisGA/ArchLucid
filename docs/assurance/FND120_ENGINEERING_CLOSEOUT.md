# FND-120 — engineering closeout (2026-12-07)

**Status:** Engineering tracking **closed**. Policy remains **advisory**; it does not authorize operational change. **FND-121** portfolio uncertainty engineering is also closed ([FND121 engineering closeout](FND121_ENGINEERING_CLOSEOUT.md)); **FND-122** preflight gates remain on the active backlog.

## Verified engineering scope

| Slice | Evidence |
| --- | --- |
| Settings API + revisioned PUT, scope, validation | `OperationalSafetyPolicyRules`, Admin `OperationalSafetySettingsController` |
| Disposable SQL settings receipt | `OperationalSafetySettingsSqlIntegrationTests.Policy_overrides_require_admin_scope_revision_and_durable_audit` ([architecture closeout](../architecture/FND120_GOVERNED_OPERATIONAL_SAFETY.md#verified-mounted-closeout)) |
| Mounted policy appendix (continuity coverage) | `Fnd118DependencyCoverageSqlIntegrationTests.VerifyMountedPolicyConstraintsAsync` on **Architecture** and **SecureNow inventory** |
| Planning facts on signed continuity | `SignedOperationalContinuitySourceTests` + continuity policy appendix reader |
| JSON policy-evaluator oracle | `tests/assurance/fnd120/policy-evaluator-oracle-cases.json` (nine cases) + `Fnd120PolicyOracleHarnessTests` |
| Unit regression | `OperationalSafetyPolicyRulesTests` |
| PR assurance | `.github/workflows/fnd120-offline-assurance.yml` ([#10028](https://github.com/joefrancisGA/ArchLucid/pull/10028)) |
| Offline slice index | [FND120 offline slice](FND120_OFFLINE_SLICE.md) |

## Explicitly not closed here

| Follow-up | Tracking |
| --- | --- |
| Operator workbench UI for operational-safety settings (API + generated client types exist) | Future product/UI backlog — not owner GTM execution |
| Broader typed defaults catalog beyond tenant settings table | Covered by downstream **FND-087**–**092** / portfolio rows as applicable |

## Commands (local regression)

```bash
export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~Fnd120PolicyOracleHarnessTests|FullyQualifiedName~OperationalSafetyPolicyRulesTests'
dotnet test ArchLucid.Api.Tests/ArchLucid.Api.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~OperationalSafetySettingsSqlIntegrationTests|FullyQualifiedName~SignedOperationalContinuitySourceTests'
```

Mounted continuity + policy appendix (disposable SQL):

```bash
dotnet test ArchLucid.Api.Tests/ArchLucid.Api.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~Both_products_render_only_matching_signed_continuity_evidence_through_authenticated_http'
```