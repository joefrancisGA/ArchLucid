> **Scope:** Contributors implementing scoped finding correlation and legacy-key compatibility. This ADR does not activate V2 matching or change governance dispositions.

# ADR FND-006 — Cross-product finding identity and deduplication

**Superseded for acceptance status by** [ADR 0112](../architecture/adrs/0112-fnd-006-finding-identity-correlation.md) (**Accepted** 2026-12-10). This file retains the original November 2026 draft and FND-062 analysis.

Status: Proposed draft; see ADR 0112 for accepted additive correlation schema scope.

## Existing authoritative design
Accepted `docs/architecture/adrs/0063-cross-review-finding-identity.md` defines run-scoped unique `findingId`, cross-run policy-rule/fingerprint correlation, fuzzy possible-match fallback, and no automatic transfer of governance dispositions.

Code:
- `ArchLucid.Application/Findings/NormalizedFindingFingerprintNormalizer.cs` computes SHA-256 over lowercased whitespace-normalized category and message. `TryBuildDedupeKey` requires `PolicyRuleId`.
- `ArchLucid.Decisioning/Findings/FindingSnapshotMergeKey.cs` uses similar normalization for `Finding.Category` and `Finding.Title`, but lowercases policy rule IDs while the application normalizer only trims them.
- `ArchLucid.Contracts/Findings/CrossReviewFindingCorrelationResult.cs` tracks policy and fuzzy match counts.

**Observed seam:** policy-rule casing differs between two existing key producers. Do not assume their string outputs are interchangeable or change either legacy algorithm without compatibility tests.

## Proposed additive boundary
`schemas/findings/identity-correlation/1.0.0.schema.json` describes a correlation *record*, not a replacement for run-scoped `FindingId`. It carries tenant, run, finding ID, matching method, confidence class and lifecycle status. Fuzzy correlation must always be marked `possible-match`.

## Safety invariants
- Tenant identity is authenticated by the caller; a tenant field alone is not isolation. Never deduplicate across tenant boundaries.
- A hash collision or common normalized title does not establish identical root cause. Compare asset scope, policy, evidence and code location before merging counts.
- A stable fingerprint is a correlation hint, not a unique immutable defect identifier.
- Changes in source revision do not automatically mean a new defect or a verified fix.
- `resolved` requires independent evidence that the defect no longer exists; `reopened` requires prior resolution and rediscovery.
- Never transfer approvals, suppressions or human dispositions across runs automatically.
- For Aspects metrics, preserve raw discoveries, distinct confirmed defects, and possible duplicates as separate counts with audit links.

## Before runtime integration
Build adapters for actual source DTOs, reconcile policy rule normalization, add cross-run/tenant/collision tests, and establish an authoritative lifecycle transition store. This PR only defines the additive schema and isolated validation.

## FND-062 compatibility baseline

Both existing key producers delegate to `ArchLucid.Core/Findings/FindingCorrelationKeyV1.cs`. V1 shares token normalization and hashing but deliberately keeps both historical policy rule casing profiles and the unhashed snapshot fallback. “V1” labels the implementation contract, not a new wire prefix. Neither producer changes emitted keys, matching behavior, stored finding IDs, or evidence and governance provenance.

The shared code only formats input. It does not authenticate tenant, workspace or asset scope, and its legacy pipe-delimited input is not an unambiguous identity encoding. Before enabling a canonical format, validate scope and collision cases, define how mixed-version comparisons are read, and keep the historical formats available for compatibility. Do not use a fuzzy match as an authoritative identity or rewrite existing records.

## FND-062 scoped canonical candidate

V2 is an additive policy correlation key, not a new finding ID or authorization mechanism. It requires a caller-verified tenant/workspace/project and a single authoritative, provider-qualified or otherwise namespaced asset key. The formatter treats the asset key as opaque and compares it ordinally. Missing or ambiguous asset bindings, missing policy/category/text, and malformed UTF-16 do not produce a key. The caller must not manufacture a binding from a title, node position, or an unverified payload field.

The canonical string is `fnd:v2:` followed by lowercase SHA-256 hex. The hash starts with the fixed UTF-8 domain `archlucid/finding-correlation/v2`. It then takes these fields in order, each with a four-byte big-endian UTF-8 byte length: tenant, workspace, and project GUIDs in lowercase `N` format, the exact asset key, trimmed invariant-lowercase policy rule ID, and the normalized category and text. Category and text retain ADR 0063 token normalization. Separate field lengths eliminate ambiguities in the legacy pipe-joined input. A matching digest is still only a correlation candidate.

For cloud resources, `FindingCorrelationAssetKey` maps the durable directory ID to `cloud-resource:{id:N}` only when the directory row matches all three project coordinates. Read the record through the authorized project, then establish the link to the finding's evidence before projecting the ID. The adapter does not fall back to a provider identifier or display label.

Both producers can rebuild the canonical key for legacy policy material when the authorized original source row reproduces that producer's exact V1 key. This is a read-time projection, not a mapping from an opaque historical hash. A fuzzy key, unrelated legacy key, or a key without trusted scope is not upgraded. Compare the two independently rebuilt V2 keys, not the legacy strings. No legacy finding IDs, dispositions, evidence, or exports are rewritten.

Production comparison and snapshot merging continue to use V1. The current finding DTOs do not supply a verified stable asset binding for every entry, and changing the merge path can change which records are withheld or kept. Switch only after a read-only comparison on a cohort with verified bindings measures missing bindings, disagreements, and collisions. Leave unmatched or ambiguous findings distinct. Neither key format makes a fuzzy match authoritative.

### Read-only cohort result

`FindingCorrelationReadOnlyCohortTests` runs the production declaration security finding engine on local Azure storage graphs and reads the seeded in-memory identity directory through its exact-scope API. For a V2 candidate it requires one related graph node, the engine's concrete citation for that node's source resource, and a directory row for the same resource in the exact project. No display-name, prose, or tenant-only lookup is used. It also checks that the review and snapshot adapters agree and leave the source finding ID and V1 key unchanged.

| Result on the 11 fixture pairs | Count |
| --- | ---: |
| Equal V1 keys | 9 |
| Equal V2 keys (same asset across observations) | 1 |
| Different V2 keys | 5 |
| V2 unavailable | 5 |
| Equal V1 keys with different V2 keys (subset of the 5 differences) | 4 |

The four separated pairs differ by asset, project, workspace, or tenant. The remaining difference is a change to the finding text on the same asset. The five unavailable pairs lack an in-scope directory binding, have ambiguous or inconsistent evidence, or have no policy key. Neither an unavailable key nor different text proves that a finding is new or resolved. V1 counts describe equality of key strings on deliberately paired fixtures, not cross-scope matching in the live product.

On the six independently labelled, scorable fixture pairs, V1 key equality
had **4 false merges and 1 false split**, while V2 had **0 false merges and 1
false split**. The split was a wording change for the same scoped resource and
control. The five unavailable V2 pairs are reported separately, not credited as
correct splits. The V1 counts describe raw key equality on the same pairs, not
the surrounding live scope gates. The comparison did not mutate findings, existing
IDs, or persisted configurations.

Reproduce with `dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release --filter FullyQualifiedName~FindingCorrelationReadOnlyCohortTests`. This is a fixture-based comparison using real engine and directory code. It is not a measurement of deployed data or production binding coverage. The next rollout gate is a read-only run on an authorized representative cohort with stable asset evidence. V1 remains active pending that run.
