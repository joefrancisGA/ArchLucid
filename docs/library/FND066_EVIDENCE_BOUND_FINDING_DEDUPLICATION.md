> **Scope:** Contributor and operator reference for evidence-bound finding deduplication posture (FND-066).

# FND-066 evidence-bound finding deduplication

The read-only preview checks deterministic equivalence first. FND-062's canonical scope-bound correlation key determines candidate identity, and ADR 0063's existing ordered payload comparer checks exact equivalence. Existing live V1 correlation and merge paths are unchanged. An optional model suggestion is untrusted input, not a decision. The preview does not invoke a model or create review work.

## Operator preview

`POST /v1/authority/compare/finding-deduplication-preview` requires ReadAuthority, the normal Authority tier and rate limits, and current read access to **both** runs. The route is off by default and is not in the public API description. To opt in only on a controlled host, set `Findings:EvidenceBoundDeduplicationPreview:Enabled=true` and configure `AllowedScopes` entries containing exact `TenantId`, `WorkspaceId`, and `ProjectId` GUIDs. An empty allowlist permits nothing. Disable the flag to roll back without changing persisted data.

Send `left` and `right`, each with `runId`, `findingsSnapshotId`, `findingId`, and `cloudResourceId`. Optionally send `proposal` with `leftSnapshotId`, `leftFindingId`, `leftCitations`, `rightSnapshotId`, `rightFindingId`, and `rightCitations`. The content limit is 32 KiB. A success returns a no-store response with only `disposition`. Hidden, denied, missing, or mismatched run anchors return 404. An invalid selection returns 400. A scoped manifest whose seal cannot be verified returns a generic 409.

The reader checks both grants before reading either manifest, then validates both seals and their run/context/graph/findings anchors before hydrating payloads. The supported shape is one Azure resource graph node and one exact ARM citation per finding. The persisted citation must equal the node's source ID, and that ID must independently match the selected resource directory row in the exact project. Multi-resource findings, other provider IDs, duplicate selectors within a snapshot, and unsupported citation forms are not guessed. The caller's resource ID selects a row but does not prove a binding, and proposal citations never become resolved evidence.

| Input | Disposition |
| --- | --- |
| Same project and verified asset, same canonical identity, equal payload and resolved evidence | `ExactDuplicate` indication only |
| Same identity but conflicting recommendations, severity, provenance, or another non-equivalent payload | `HumanReviewRequired` |
| Lexically different pair with exact snapshot and finding IDs, and citations bound on both sides | `HumanReviewRequired` |
| Verified distinct assets, self-comparison, or unverifiable source provenance | `NotComparable` |
| Different identity with no proposal or an unsupported or misbound proposal | `NoMatch` |

No result can delete, combine, edit, promote, transfer review disposition, or make either source authoritative. Both originals stay intact.

## Verification and rollout gate

The sealed fixture cohort compares each independently labeled pair with and without a suggestion. It covers a repeat observation, conflicting guidance, a valid lexical variant, forged citations, a wrong snapshot, and two distinct assets with valid citations. Separate cases cover revoked access, wrong scope and snapshot anchors, altered seals, ambiguous nodes and findings, missing or mismatched citations, and an out-of-scope directory binding. This measures adjudication and binding behavior, not a live model's accuracy.

Before enabling a live model or operator routing, use an authorized, independently labeled representative cohort. Compare suggestions with the deterministic baseline. Report accepted review candidates, false positives, missed candidates, and not-comparable coverage by finding and evidence type. Set an acceptance threshold with the review owner before rollout, keep human adjudication, and do not treat a synthetic cohort as customer validation.
