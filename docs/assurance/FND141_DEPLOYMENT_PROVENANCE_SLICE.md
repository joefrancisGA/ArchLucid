# FND-141 — deployment provenance graph (engineering slices 1–5)

**Status:** Engineering **closed** (2026-12-09). **Backlog:** removed from active Critical table; see [engineering closeout](FND141_ENGINEERING_CLOSEOUT.md).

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

## Delivered in slice 4

- Linkage kinds `inventoryCloudResource` node and `linkedToInventory` edge.
- `DeploymentConfigurationProvenanceInventoryJoiner` joins observed runtime ARM ids to Azure inventory snapshot resource rows (scoped id match; explicit unknown/ambiguous gaps).
- `DeploymentConfigurationProvenanceFourRealityAnnotator` applies SA-12 observed vs Terraform-intended posture drift markers on inventory-linked nodes (no diagram/historical inference in this path).
- Enricher loads `IAzureInventorySnapshotRepository.TryGetSnapshotDetailAsync` after advisory Terraform mapping.
- Regressions: `DeploymentConfigurationProvenanceInventoryJoinerTests`, `DeploymentConfigurationProvenanceFourRealityAnnotatorTests`.

## Delivered in slice 5

- UI: `RunDetailDeploymentProvenanceSection` embedded in post-commit **Advanced analysis** on the evidence tab.
- Export: `RunExportPackageBuilder` serializes pinned provenance into run export ZIP as `deployment-provenance.json`.
- Regressions: `RunDetailDeploymentProvenanceSection.test.tsx`, `RunExportPackageBuilderTests` (provenance hook).

## Explicitly not claimed

- Dedicated SQL persistence column or pre-finalize gates.
- Parameter-binding graphs, pipeline artifacts, or policy-version lineage beyond Terraform state + inventory capture.
- Module version inference from module address naming.

**FND-142 slice 1** consumes shared-module candidates from pinned provenance — see [FND142 slice](FND142_SYSTEMIC_ROOT_CAUSE_SLICE.md).