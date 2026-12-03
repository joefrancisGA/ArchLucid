# FND-180 sample trace — audit evidence ZIP producer boundary

This sample concerns the audit evidence ZIP's `Verification-Provenance.json`, not the general provenance contract for every Authority report.

The [producer](../../ArchLucid.Application/InfraEvidence/InventoryVerificationProvenanceProjection.cs) records a scoped inventory observation as `DeterministicEvidence` and `Independent`, with the verifier version, captured time, evidence row and subject. The [ZIP projection](../../ArchLucid.Application/InfraEvidence/AuditEvidence/AuditEvidencePackageProjectionBuilder.cs) reads only a hash-verified collected item, validates the exact tenant/workspace/project and pinned inventory/row, and includes only independent deterministic receipts. An enum or a display label is not a producer record.

| Verification input | Result on this export |
| --- | --- |
| Valid independent deterministic inventory receipt | Export the strongly bound record and commit the entry in the package hashes. |
| Self-check / same generator | Not a deterministic inventory receipt. Do not attach it as evidence on this export. |
| Independent model assessment | A distinct method in the contract. This export does not produce or include one as an inventory receipt. |
| Human adjudication | A distinct method in the contract. This export does not synthesize it from the report text or attach it as deterministic inventory evidence. |
| Missing receipt | No `Verification-Provenance.json` entry. Absence of a receipt is unknown, not an independent verification or proof of absence. |

The [collection and historical-artifact test](../../ArchLucid.Persistence.Tests/InfraEvidence/AuditEvidenceSnapshotCollectionServiceTests.cs) serializes a current ZIP, checks the receipt identities and package hash, and checks the older ZIP remains unchanged and has no receipt entry. [Retained hosted download TRX](https://github.com/joefrancisGA/ArchLucid/actions/runs/46857317894/artifacts/15592816990) also contains passing exact network, TLS, and shared-key download cases and missing/mismatched report controls. This is a trace of the existing deterministic producer and export boundary. No new self-check, model or human producer was activated.
