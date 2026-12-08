# FND-187 engineering closeout — inventory forensic ARM JSON

**Status:** Engineering **closed** for delivered hosted extractor scope (2026-12-08). **Merged:** [#10279](https://github.com/joefrancisGA/ArchLucid/pull/10279) on `master`. Floor: [`INVENTORY_COMPLETENESS_AND_DATA_FLOW_FLOOR.md`](../securenow/INVENTORY_COMPLETENESS_AND_DATA_FLOW_FLOOR.md). **Not** the AI exposure FND-187 in [`FND187_ENGINEERING_CLOSEOUT.md`](FND187_ENGINEERING_CLOSEOUT.md).

## Shipped

| Area | Behavior |
| --- | --- |
| **List retention** | `GetOnlyHostedAzureArmReadClient` stores raw list JSON per resource id. |
| **Thin detection** | `HostedAzureArmListDocumentCompletenessEvaluator` triggers Reader GET when `properties` is missing, status-only, or only trivial nested shells (empty objects/arrays, null/blank strings). |
| **Reader GET** | `HostedAzureForensicArmResourceDocumentCollector` + type-scoped api-version resolver. |
| **Secrets** | **FND-186** `AzureExtractorPackageSecretPathCatalog.RedactArmResourceDocument` before package write. |
| **Package index** | `arm-resource-documents.json` rows with `captureSource`, `status`, optional inline `document`, `packageSpillEntry`, `artifactBlobUri`. |
| **In-ZIP spill** | Documents over 512 KiB UTF-8 → `arm-resource-documents/spill/{sha256}.json`. |
| **Blob spill at ingest** | `AzureExtractorForensicArmDocumentBlobOffloader` on persist when `IArtifactBlobStore` can write; stored `PackageBytes` drop spill entry bytes. |
| **Read path** | `AzureExtractorPackageInventoryReader` hydrates in-ZIP spills; `AzureExtractorForensicArmDocumentBlobHydrator` for blob pointers during snapshot materialize. |
| **Materialize metrics** | `AzureInventorySnapshotMaterializeResult` exposes `ForensicArmResourceDocumentCount` and `ForensicArmResourceDocumentHydratedCount`. |
| **GET budget (stub)** | 2,000 Reader GET attempts per collection + manifest warning `forensic-arm-reader-get-budget-exhausted:{cap}`. |
| **E2E unit path** | Collector HTTP stub → ZIP → inventory reader with FND-186 redaction (Integrations tests). |
| **Package size (stub)** | Manifest warning `comprehensive-collection-package-byte-size-large` when ZIP ≥ 48 MiB (FND-192 precursor). |

**PR track:** [#10279](https://github.com/joefrancisGA/ArchLucid/pull/10279) (`cursor/fnd-187-forensic-arm-json-2916`).

## Verification commands

```bash
dotnet test ArchLucid.Integrations.AzureExtractor.Tests --filter 'FullyQualifiedName~ForensicArm|FullyQualifiedName~HostedAzureArmListDocumentCompleteness'
dotnet test ArchLucid.Application.Tests --filter 'FullyQualifiedName~ForensicArmDocumentBlob'
dotnet test ArchLucid.Core.Tests --filter 'FullyQualifiedName~SpillPaths'
```

## Open follow-ups (tracked on downstream rows)

| Item | Backlog |
| --- | --- |
| **Auto-flatten consumer** | **FND-188** — read hydrated forensic JSON from materialize path. |
| **GET / size policy** | **FND-192** — per-subscription GET budget and policy-linked stop rules (beyond collection-wide stub). |
| **Truncation heuristics** | Optional hardening when list JSON looks full but omits nested bodies (beyond trivial-empty detection). |
| **Golden ZIP bytes** | Optional committed fixture; dynamic HttpClient round-trip tests cover list→GET→redacted read today. |
| **Persisted counts** | Optional SQL/materialize request fields for forensic document counts (metrics on materialize result only today). |

## What is next in the inventory floor sequence

1. **FND-188** — auto-flatten non-secret properties with row-size cap pointing at forensic document.
2. **FND-189** — strict flattened-key manifest + fixture CI.
3. **FND-190** — Data flow floor oracle.