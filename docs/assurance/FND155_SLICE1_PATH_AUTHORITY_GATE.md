> **Scope:** Contributor — engineering slice for FND-155 reporting authority on path detail reads; rank/report/finding/UI propagation is slices 2–4 ([closeout](FND155_ENGINEERING_CLOSEOUT.md)).

# FND-155 slice 1 — path authority gate and path-detail reporting

## Scope delivered

- `AttackerSecurityStatePathAuthorityGateEvaluator` maps FND-154 bounded reachability + FND-153 feasibility to reporting gates.
- `SuppressAuthoritativeExposureClaims` blocks treating weakest-hop confidence alone as confirmed exposure when feasibility is not `feasible` with a complete search.
- `model-supported` reporting is allowed only for feasible, search-complete paths; never sets `AuthorizesExecution`.
- `SecurityEvidencePathDetailResponse.StateAwarePathAuthority` populated on path detail reads when hops exist.
- API: `GET /v1/operational-security/paths/{pathId}/attacker-state-path-authority`

## Still open

- See [engineering closeout](FND155_ENGINEERING_CLOSEOUT.md) for non-DTO export follow-on only.

## Verification

- `AttackerSecurityStatePathAuthorityGateEvaluatorTests`
- Controller test for authority endpoint