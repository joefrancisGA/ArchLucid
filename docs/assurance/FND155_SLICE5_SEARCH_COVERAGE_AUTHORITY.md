> **Scope:** Contributor — FND-155 authority surfaces honor snapshot search-coverage withholding.

# FND-155 slice 5 — search coverage on authority paths

## Scope delivered

- `AttackerSecurityStateTraceAssembly` + `AttackerSecurityStateTraceCoverageGapEnricher` shared by query service, gate evaluator, and resolver.
- `AttackerSecurityStatePathAuthorityResolver`, rank list/detail, attack-path report enricher, path inspector detail, and remediation prioritization load snapshot search-coverage rows before authority mapping.

## Verification

- `AttackerSecurityStateTraceQueryServiceTests`
- `SecurityEvidencePathRankQueryServiceTests` / `SecurityEvidencePathInspectorQueryServiceTests` (compile + existing authority expectations)