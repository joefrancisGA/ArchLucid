# FND-187 engineering closeout — inventory forensic ARM JSON

**Status:** Engineering substantially complete on hosted extractor path (2026-12-08). Floor: [`INVENTORY_COMPLETENESS_AND_DATA_FLOW_FLOOR.md`](../securenow/INVENTORY_COMPLETENESS_AND_DATA_FLOW_FLOOR.md). **Not** the AI exposure FND-187 in [`FND187_ENGINEERING_CLOSEOUT.md`](FND187_ENGINEERING_CLOSEOUT.md).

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

**PR track:** [#10268](https://github.com/joefrancisGA/ArchLucid/pull/10268) (`cursor/fnd-187-forensic-arm-json-2916`).

## Verification commands

```bash
dotnet test ArchLucid.Integrations.AzureExtractor.Tests --filter 'FullyQualifiedName~ForensicArm|FullyQualifiedName~HostedAzureArmListDocumentCompleteness'
dotnet test ArchLucid.Application.Tests --filter 'FullyQualifiedName~ForensicArmDocumentBlob'
dotnet test ArchLucid.Core.Tests --filter 'FullyQualifiedName~SpillPaths'
```

## Remaining (not blocking merge of core collector/package/ingest)

| Item | Notes |
| --- | --- |
| **FND-188 consumer** | Auto-flatten must read hydrated forensic JSON from materialize path. |
| **FND-192** | Per-subscription GET budget and policy-linked stop rules (beyond collection-wide stub). |
| **Truncation heuristics** | Type-specific signals when list JSON looks full but omits nested bodies (beyond trivial-empty detection). |
| **Golden ZIP bytes** | Committed fixture archive optional; dynamic HttpClient round-trip tests cover list→GET→redacted read today. |
| **FND-186 closeout PR** | Docs-only inventory secret catalog closeout if [#10249](https://github.com/joefrancisGA/ArchLucid/pull/10249) still open. |

## What is next in the inventory floor sequence

1. **Merge FND-187** when CI green.
2. **FND-188** — auto-flatten non-secret properties with row-size cap pointing at forensic document.
3. **FND-189** — strict flattened-key manifest + fixture CI.
4. **FND-190** — Data flow floor oracle.