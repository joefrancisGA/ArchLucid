# FND-141 engineering closeout — deployment provenance graph

**Status:** Engineering **closed** for the delivered slices below (2026-12-09).

## Shipped surfaces

| Slice | Deliverable |
| --- | --- |
| **1–3** | Terraform-show-json graph builder, snapshot pin, advisory Terraform join, enricher, read API (`GET /v1/architecture/reviews/{runId}/deployment-provenance`). See [slice log](FND141_DEPLOYMENT_PROVENANCE_SLICE.md). |
| **4** | `DeploymentConfigurationProvenanceInventoryJoiner` — observed runtime ARM → inventory cloud resource rows; `DeploymentConfigurationProvenanceFourRealityAnnotator` — SA-12 posture drift markers on inventory-linked nodes. |
| **5** | Operator summary in review **Advanced analysis** (`RunDetailDeploymentProvenanceSection`); run export ZIP includes `deployment-provenance.json` when pinned. |

## Verification

```bash
export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~DeploymentConfigurationProvenance|FullyQualifiedName~DeploymentProvenance'
dotnet test ArchLucid.ArtifactSynthesis.Tests/ArchLucid.ArtifactSynthesis.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~BuildRunExportPackage'
cd archlucid-ui && npm run test -- --run src/components/runs/RunDetailDeploymentProvenanceSection.test.tsx
```

## Out of scope (long-form intent)

- Dedicated SQL provenance tables (graphs remain on context snapshot `SourceHashes`)
- Parameter-binding, pipeline artifact, and policy-version lineage beyond Terraform state + inventory capture
- Module version inference from naming similarity
- Pre-finalize provenance completeness gates