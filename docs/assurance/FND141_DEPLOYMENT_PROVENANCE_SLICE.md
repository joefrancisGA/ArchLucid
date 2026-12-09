# FND-141 — deployment provenance graph (engineering slices 1–3)

**Status:** In progress (2026-12-08). **Backlog:** `ACTIVE_TECHNICAL_BACKLOG.md` **FND-141**.

## Delivered in slice 1

- Shared linkage kinds on `ArchitectureLinkageKinds.DeploymentConfiguration` (module instance, terraform resource, observed runtime ARM id; `governedBy`, `derivedFrom`, `deployedBy`, `configuredBy`, `observedFrom`, `explicitDependsOn`).
- Wire contract `DeploymentConfigurationProvenanceGraph` (nodes/edges reuse `ArchitectureLinkageNode` / `ArchitectureLinkageEdge`).
- Read-only builder `TerraformShowJsonInfrastructureDeclarationParser.BuildDeploymentProvenanceGraph` for pinned `terraform-show-json` declarations: nested modules, explicit `depends_on`, ARM `values.id` observation links, explicit `module_source` / `module_version` only when present in state JSON.
- Focused regressions: `ArchLucid.ContextIngestion.Tests/TerraformShowJsonDeploymentProvenanceGraphTests.cs`.

## Delivered in slice 2

- Connector normalization attaches provenance graphs for `terraform-show-json` (`InfrastructureDeclarationsPayloadNormalizer` → `NormalizedContextBatch.DeploymentProvenanceGraphs` → `ConnectorPipelineStagesOutcome`).
- `ContextIngestionService` pins JSON on `ContextSnapshot.SourceHashes` under `ContextScopeMetadataKeys.DeploymentProvenanceGraphs` via `DeploymentProvenanceGraphSnapshotCodec`.
- Advisory join helper `DeploymentConfigurationProvenanceAdvisoryJoiner` (ARM id → advisory Terraform mapping row; explicit ambiguity/gap markers).
- Regressions: `DeploymentProvenanceGraphSnapshotCodecTests`, `InfrastructureDeclarationsPayloadNormalizerTests` (terraform-show-json), `ContextIngestionServiceTests` (pin), `DeploymentConfigurationProvenanceAdvisoryJoinerTests`.

## Delivered in slice 3

- `ContextIngestionRequest.AdvisoryTerraformInventorySnapshotId` optional override; authority pipeline resolves bound architecture inventory snapshot when omitted.
- `DeploymentProvenanceAdvisoryEnricher` runs after connector ingestion, loads advisory Terraform mappings, rewrites pinned graphs, records `ContextScopeMetadataKeys.AdvisoryTerraformInventorySnapshotId`.
- Read API: `GET /v1/architecture/reviews/{runId}/deployment-provenance` (`DeploymentConfigurationProvenanceQueryService`).
- Regressions: `DeploymentProvenanceAdvisoryEnricherTests`, `DeploymentConfigurationProvenanceQueryServiceTests`.

## Explicitly not claimed

- Join to live Azure inventory resource graph (beyond advisory Terraform rows) or SA-12 four-reality drift (**FND-141** remainder).
- Dedicated SQL persistence column, UI surfaces, or pre-finalize gates.
- Parameter-binding graphs, pipeline artifacts, or policy-version lineage.
- Module version inference from module address naming.

## Next slices (ordered)

1. Runtime inventory graph joins beyond advisory Terraform mapping rows.
2. UI operator surfaces and export bundle inclusion.

**FND-142 slice 1** now consumes shared-module candidates from pinned provenance — see [FND142 slice](FND142_SYSTEMIC_ROOT_CAUSE_SLICE.md).