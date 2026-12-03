> **Scope:** Deterministic comparison of typed assertions supplied by authorized evidence adapters. This is not source adjudication, an effective-reachability assessment, or a migration of existing findings.

# FND-113 — scoped evidence contradiction detection

The typed entry point on `IEvidenceValidationPipeline` reuses FND-112's assertion claim and normalized receipt, canonical cloud resource identity, provenance, and the authorized project/snapshot fingerprint binding. It is separate from the established prose/citation and model-assisted path. It never calls a provider or model.

The caller supplies the canonical cloud resource GUID from the existing scoped identity directory. An adapter may include the original provider resource alias, but alias spelling never associates records or authorizes access. Inputs with a different tenant, workspace, project, snapshot or evidence fingerprint are ignored before any assertion metadata is inspected. The adapter must certify evidence provenance, collection permission, and completeness for the property. An evidence reference identifies an assertion within its artifact, not merely the whole artifact if it contains many observations. The pipeline retains original assertions and their lineage in the result and issues an FND-112-compatible canonical receipt only when it can compare the input.

## Comparison rules

- The initial mappings cover Azure Storage account blob-public-access and network-access properties, Azure SQL server network access, and explicit duration observations for Azure Storage blob-service soft-delete retention. They normalize audited property aliases, boolean/network states, and supported duration units without guessing units, inferring a missing value, or promoting an account setting to container reachability.
- A comparison requires the same canonical resource, property, desired/observed/effective semantics and control/data plane, with overlapping half-open applicability intervals. Merely touching intervals or a chain of overlapping intervals does not make all records comparable.
- Equal normalized observations in the same interval group together without discarding their source references. Differing values with genuine overlap produce an explicit conflict with the precise overlap and both sets of original assertions, evidence references and lineage dependencies. Inconsistent reuse of the same assertion reference for the same claim is quarantined rather than treated as independent evidence.
- The report distinguishes `Conflict`, `NoConflictObserved`, `Incomparable`, `Incomplete` and `InvalidBatch`. A report can contain an observed conflict and other incomplete assertions. No-conflict status applies only to the compared sample and cannot imply secure, effective, or complete coverage.

FND-113 does not select a winning source, use severity to resolve a dispute, substitute live values during replay, or persist new state. FND-114 owns reconciliation and policy evaluation using the applicable FND-112 revision. Existing prose/citation callers are unchanged. Adapters must explicitly submit typed receipts to these comparisons. Scope isolation and determinism are validated by targeted fixtures, not by running either product against customer infrastructure.

## Verified engineering closeout

[PR #8472](https://github.com/joefrancisGA/ArchLucid/pull/8472) delivered scoped typed normalization and contradiction detection for the initial Azure Storage and SQL assertion families. At [the implementation revision](https://github.com/joefrancisGA/ArchLucid/commit/febdfc3738a8885ccf4a13a8e6e8ce7b560130be), the PR recorded an analyzer-enabled Application Release build and 40 passing focused checks. Those checks cover comparison semantics, aliases and units, exact overlap, incomplete inputs, duplicate evidence, and tenant/snapshot isolation.

At [the closeout revision](https://github.com/joefrancisGA/ArchLucid/commit/1f7d223663721a504827ae2b4f1ce3fafde2755b), all five FND-113 implementation and test files matched those tested Git blobs byte for byte. This closeout reuses that scoped evidence and does not claim a fresh test run.

This covers typed receipts submitted by authorized adapters. It does not declare one source authoritative in a conflict, certify live provider or product rollout, or alter prose callers, existing findings or sealed history. FND-114 reconciliation and FND-115 human review remain separate.
