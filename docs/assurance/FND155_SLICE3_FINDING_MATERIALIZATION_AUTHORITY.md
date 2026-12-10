> **Scope:** Contributor — FND-155 slice 3 propagates path authority onto operational-security finding detail and remediation prioritization read models.

# FND-155 slice 3 — finding materialization authority

## Scope delivered

- `OperationalSecurityFindingDetailResult.StateAwarePathAuthority` when the finding cites a `PathId` and stored hops exist.
- `RemediationPrioritizedFinding.StateAwarePathAuthority` on ranked open-findings rows with the same rule.
- `RemediationPrioritizationExplanation.StateAwarePathAuthority` on score explanation reads.
- Shared resolver: `AttackerSecurityStatePathAuthorityResolver` (rank list/detail already use it).

All surfaces keep `AuthorizesExecution: false`.

## Still open

- Operator UI honesty for rank/finding reader copy — see [slice 4](FND155_SLICE4_UI_AUTHORITY_HONESTY.md).
- Export bundles that materialize findings outside these API DTOs.

## Verification

- `OperationalSecurityFindingDetailAuthorityTests`
- `SecurityEvidencePathRankQueryServiceTests` (slice 2)
- OpenAPI contract snapshot refresh after merge