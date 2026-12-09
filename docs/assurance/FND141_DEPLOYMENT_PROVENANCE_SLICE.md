# FND-141 — deployment provenance graph (engineering slices 1–2)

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

## Explicitly not claimed

- Automatic advisory join during ingestion (no snapshot-scoped mapping load on `ContextIngestionRequest` yet).
- Join to live Azure inventory snapshots or SA-12 four-reality drift (**FND-141** remainder).
- API/UI surfaces, dedicated SQL persistence column, or pre-finalize gates.
- Parameter-binding graphs, pipeline artifacts, or policy-version lineage.
- Module version inference from module address naming.

## Next slices (ordered)

1. Wire advisory Terraform mapping load (inventory snapshot id) into ingestion or post-ingest enrichment.
2. Expose read API for operators (scoped, tenant-gated).
3. Feed **FND-142** root-cause candidate edges from shared module instances.