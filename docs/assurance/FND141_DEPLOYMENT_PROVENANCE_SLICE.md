# FND-141 — deployment provenance graph (engineering slice 1)

**Status:** In progress (2026-12-08). **Backlog:** `ACTIVE_TECHNICAL_BACKLOG.md` **FND-141**.

## Delivered in this slice

- Shared linkage kinds on `ArchitectureLinkageKinds.DeploymentConfiguration` (module instance, terraform resource, observed runtime ARM id; `governedBy`, `derivedFrom`, `deployedBy`, `configuredBy`, `observedFrom`, `explicitDependsOn`).
- Wire contract `DeploymentConfigurationProvenanceGraph` (nodes/edges reuse `ArchitectureLinkageNode` / `ArchitectureLinkageEdge`).
- Read-only builder `TerraformShowJsonInfrastructureDeclarationParser.BuildDeploymentProvenanceGraph` for pinned `terraform-show-json` declarations: nested modules, explicit `depends_on`, ARM `values.id` observation links, explicit `module_source` / `module_version` only when present in state JSON.
- Focused regressions: `ArchLucid.ContextIngestion.Tests/TerraformShowJsonDeploymentProvenanceGraphTests.cs`.

## Explicitly not claimed

- Join to live Azure inventory snapshots, advisory Terraform mappings, or SA-12 four-reality drift (**FND-141** remainder).
- API/UI surfaces, persistence, or pre-finalize gates.
- Parameter-binding graphs, pipeline artifacts, or policy-version lineage.
- Module version inference from module address naming.

## Next slices (ordered)

1. Bind provenance graph pins to context snapshots and advisory Terraform mapping rows.
2. Expose read API for operators (scoped, tenant-gated).
3. Feed **FND-142** root-cause candidate edges from shared module instances.