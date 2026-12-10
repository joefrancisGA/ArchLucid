# FND-195 — Replaceable-unit registry (engineering closeout)

**Status:** Engineering complete for the delivered registry scope (2026-12-09).

## Delivered

| Artifact | Role |
| --- | --- |
| [`docs/architecture/data/replaceable-unit-registry.v1.json`](../architecture/data/replaceable-unit-registry.v1.json) | Machine-readable catalog of five replaceable units with ports, config keys, and out-of-scope boundaries |
| [`MODULAR_DEPLOYMENT_REVIEW.md`](../architecture/MODULAR_DEPLOYMENT_REVIEW.md) | Human assessment; links to the JSON contract |
| [`composition-capability-registrars.md`](../architecture/data/composition-capability-registrars.md) | Cross-link from OP-05 registrar notes |
| `ReplaceableUnitRegistryContractTests` | Architecture tests: five units, INV-006 door, type resolution |

## Units covered

1. Chat completion — `ILlmProvider` / `ILlmProviderFactory`
2. Secret provider — `ArchLucid:Secrets:Provider` / `SecretProviderKind`
3. Object store — `IArtifactBlobStore` (+ documented `BlobServiceClient` leak type)
4. Catalog engine — `ArchLucid:StorageProvider` (`Sql` / `InMemory`)
5. Product-line host — four OP-05 facade methods (all invoked in production)

## Verification

```bash
dotnet test ArchLucid.Architecture.Tests/ArchLucid.Architecture.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~ReplaceableUnitRegistryContractTests'
python3 -m unittest scripts.tests.test_fnd195_engineering_closeout_smoke
```

## Out of scope (unchanged)

- New vendor adapters, plugin loader (**FND-003**), second production host, Terraform/SQL changes
- **FND-196** boot omission proof, **FND-198** vendor-neutral ports, **FND-199** hosting-mode leaves, **FND-197** catalog cut