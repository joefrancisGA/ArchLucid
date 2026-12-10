# FND-198 engineering closeout — vendor-neutral adapter ports

**Status:** Engineering complete (2026-12-09). **ACTIVE row removed (2026-12-09).** Review: [`MODULAR_DEPLOYMENT_REVIEW.md`](../architecture/MODULAR_DEPLOYMENT_REVIEW.md).

## Shipped

| Seam | Vendor-neutral port | Production adapter (unchanged behavior) |
| --- | --- | --- |
| Embeddings | `IEmbeddingGenerationClient` (`ArchLucid.Core.Llm`) | `IOpenAiEmbeddingClient` → Azure OpenAI stack via host composition |
| Fine-tuning | `IFineTuningJobSubmissionClient` | `IFineTuningJobOrchestrator` → `AzureOpenAiFineTuningJobOrchestrator` when enabled |
| Artifact bytes | `ITenantRegionalArtifactBlobClient` + updated `ITenantRegionalArtifactBlobClients` | `AzureTenantRegionalArtifactBlobClient`; Application layer no longer references `BlobServiceClient` |
| Secrets | `ISecretProviderBackend` (+ resolver in host composition) | Key Vault and environment-variable backends registered from `ArchLucid.Host.Composition` only |

## Tests / CI

- `Fnd198VendorNeutralPortRegistrationTests` — fake adapters without Azure SDK types
- `scripts/ci/check_fnd198_vendor_neutral_ports.sh`
- Workflow `.github/workflows/fnd198-vendor-neutral-ports.yml`

## Scope boundaries

- No second-cloud Terraform estate or new production secret kind implementation.
- Persistence infrastructure (chunk upload, prefix deletion) may still use Azure SDK types internally.

## Commands

```bash
bash scripts/ci/check_fnd198_vendor_neutral_ports.sh
```