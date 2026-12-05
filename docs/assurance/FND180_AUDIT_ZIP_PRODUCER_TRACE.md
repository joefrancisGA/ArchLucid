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

## Candidate independent-model producer — topology consensus

Reviewed against `fb28a9ebf18b215b3a51fbda333942361f76305d`. The [topology consensus enricher](../../ArchLucid.Application/Agents/Evidence/TopologyProposalDualModelConsensusEnricher.cs) requests a second proposal using the same run, request and evidence. Its [secondary invoker](../../ArchLucid.AgentRuntime/TopologyProposalSecondaryCompletionInvoker.cs) selects a configured model tier but returns only the proposed changes. The enricher changes the proposed topology and writes scoped audit telemetry with the run, requested tier, disagreement count and intersection counts.

| Binding | What the producer retains | What it cannot establish |
| --- | --- | --- |
| Subject | Tenant, workspace, project and a parseable run ID in the audit event | The exact finding or topology claim, its immutable version, or whether that claim was supported or contradicted |
| Source | Both invocations receive the same evidence package | Which immutable input and evidence references supported the selected claim, or which result the second pass evaluated |
| Verifier | Configured secondary tier | Executed model and version, separate result identity, or that the second pass actually used a different model from the generator |

**Disposition:** Verified source-level gap. This is second-pass proposal agreement, not independent verification of a report claim. Do not emit `IndependentModel` or admit it into the deterministic inventory ZIP. For a bounded follow-up, capture one scoped claim, versioned source references and the actual verifier identity/version and verdict from a genuinely separate execution. Exercise missing evidence, same effective model, fallback and scope mismatch as negative controls before projecting an independent-model receipt. No producer or report behavior was changed and no live model was invoked for this review.

## Authority publication self-check

New Authority findings can carry a publisher self-check recorded before immutable publication. The publisher checks whether the finding's declared node references resolve uniquely in the exact graph bound to the same run and findings snapshot. The receipt is scoped and versioned and records an untestable result when a node is missing or ambiguous. It says nothing about the truth of the claim or freshness of external evidence.

Finding verification reports can display it as **Self-check (not independent)**. It never populates the legacy deterministic receipt field, does not authorize promotion, and is not admitted to the deterministic inventory ZIP. Previously published snapshots are not backfilled. This is a publisher graph-reference check, not a model critique or a human adjudication.
