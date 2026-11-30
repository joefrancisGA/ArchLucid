# Malicious dependency catalog provisioning (SecureNow)

Owner-supplied, digest-pinned intelligence for issue **#8178**. This is **not** live GitHub Advisory API integration. Revalidate lead advisories (for example **GHSA-764m-3ppc-5m73**) before treating catalog rows as production truth.

## Configuration

Under the existing runtime telemetry scope (see `RuntimeTelemetryProvisioning`), provision:

| Key | Purpose |
|-----|---------|
| `MaliciousDependencyCatalog:PayloadBase64` | UTF-8 JSON catalog bytes (max 1 MiB) |
| `MaliciousDependencyCatalog:VerifiedSha256` | Lowercase hex SHA-256 of raw payload bytes |

`ProvisionedMaliciousDependencyCatalogSource` accepts the catalog only when runtime telemetry is enabled, read authority passes, digest matches, catalog freshness is valid, and entries use HTTPS sources.

Successful reads derive `EvidenceId` as `malicious-dependency-catalog:sha256:{digest}`.

## Catalog JSON shape

See `tests/securenow/malicious-dependency-catalog.sample.json`.

## Invoke paths

- `POST v1/operational-security/malicious-dependency/assess-ingest` (Execute authority)
- Scope `ScheduledDependencyAssessJson` with `SecureNow:RuntimeTelemetry:DependencyAssessSchedulerEnabled=true`

Artifact `kind` values: `cyclonedx-sbom`, `npm-lock`, `nuget-lock`, `container-workload`, `oci-image-index`.

## Blast radius (#8179 hook)

Companion findings use control `securenow.dependency-identity-blast-radius` with fingerprinted identity/binding metadata only.
