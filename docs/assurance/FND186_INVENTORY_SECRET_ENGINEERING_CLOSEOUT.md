# FND-186 — inventory secret-path catalog engineering closeout (2026-12-08)

**Status:** Engineering tracking **closed** for the inventory-floor secret placeholder on hosted Azure extractor packages. This is **not** the AI agent exposure row also labeled FND-186 in [`SECURENOW_AI_AGENT_EXPOSURE_FND_PLAN.md`](../architecture/SECURENOW_AI_AGENT_EXPOSURE_FND_PLAN.md) (workload identity binding API).

**Decision record:** [`INVENTORY_COMPLETENESS_AND_DATA_FLOW_FLOOR.md`](../securenow/INVENTORY_COMPLETENESS_AND_DATA_FLOW_FLOOR.md) · **Shipped:** [#10237](https://github.com/joefrancisGA/ArchLucid/pull/10237) (`66b1b6cd1a` on `master`).

## Verified engineering scope

| Slice | Evidence |
| --- | --- |
| Package placeholder `[REDACTED_NOT_IN_PACKAGE]` | `AzureExtractorPackageSecretPathCatalog` |
| Apply before `resources.json` write | `HostedAzureExtractorZipBuilder` → `RedactProperties` on each resource property bag |
| Connection strings (including prefixed keys such as `primaryConnectionString`) | Catalog unit tests |
| Logic App `$connections` parameter secrets | JSON walk; `connectionId` preserved |
| App-setting `value` when name or value markers classify a secret | Key Vault references preserved |
| Hash/snapshot token unchanged | `AzureExtractorSensitivePropertyRedactor.RedactValue` still returns `[REDACTED]` |
| Negative tests | `AzureExtractorPackageSecretPathCatalogTests`; `BuildZip_replaces_classified_secrets_before_the_package_is_written` on raw zip bytes |

## Behavioral honesty

- Redaction runs on the **flattened property bag** written to `resources.json`. Per-resource **whole ARM forensic JSON** uses the same catalog via `RedactArmResourceDocument` on the **inventory FND-187** package path ([#10279](https://github.com/joefrancisGA/ArchLucid/pull/10279); [FND-187 inventory closeout](FND187_INVENTORY_FORENSIC_ARM_ENGINEERING_CLOSEOUT.md)).
- Companion zip entries (`app-settings-hosts`, ADF linked services, Logic App connection rows) were already host/id-only; this slice closes the leak through resource `properties`.
- Bland app-setting names with no secret marker are not classified. Workflow `definition` continues to use `[REDACTED]` via the existing structured redactor, not `[REDACTED_NOT_IN_PACKAGE]`.

## Commands (local regression)

```bash
export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.Core.Tests/ArchLucid.Core.Tests.csproj \
  --filter 'FullyQualifiedName~AzureExtractorPackageSecretPathCatalogTests'
dotnet test ArchLucid.Integrations.AzureExtractor.Tests/ArchLucid.Integrations.AzureExtractor.Tests.csproj \
  --filter 'FullyQualifiedName~BuildZip_replaces_classified_secrets'
```