# FND-120 offline assurance slice

**Status:** Engineering slice — JSON-pinned policy evaluation beyond the signed-attestation path. Does **not** close the active **FND-120** backlog row (mounted coverage expansion and broader policy receipts remain open).

## Verified offline scope

| Artifact | Role |
| --- | --- |
| `tests/assurance/fnd120/policy-evaluator-oracle-cases.json` | Nine independently authored cases pin `OperationalSafetyPolicyRules.Resolve` + `OperationalSafetyPolicyEvaluator.Evaluate` outcomes |
| `Fnd120PolicyOracleHarnessTests` | Loads the fixture from repo root (same discovery pattern as FND-119) |
| `.github/workflows/fnd120-offline-assurance.yml` | PR gate: oracle harness + `OperationalSafetyPolicyRulesTests` |
| `Fnd118DependencyCoverageSqlIntegrationTests` | Mounted HTTP policy appendix checks on **Architecture** and **SecureNow inventory** coverage (extends prior inventory-only proof) |

Settings PUT revision, transactional audit, and the disposable-SQL settings receipt remain documented in [FND120 governed operational safety](../architecture/FND120_GOVERNED_OPERATIONAL_SAFETY.md#verified-mounted-closeout).

## Local regression

```bash
export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~Fnd120PolicyOracleHarnessTests|FullyQualifiedName~OperationalSafetyPolicyRulesTests'
```

Mounted SQL case (requires disposable SQL integration infrastructure):

```bash
dotnet test ArchLucid.Api.Tests/ArchLucid.Api.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~Both_products_render_only_matching_signed_continuity_evidence_through_authenticated_http'
```

## Remaining (active backlog row)

- Additional mounted policy-evaluation receipts where not covered by settings SQL or the continuity-mounted case
- Product/UI for operational-safety administration (API already exists)
- Owner-hosted calibration and representative staging validation (not engineering closure)