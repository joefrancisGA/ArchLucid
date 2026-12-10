> **Scope:** Contributor — engineering slice for FND-151 attacker state trace contracts and read API; does not authorize promotion or live exposure claims.

# FND-151 slice 1 — attacker security state trace (evidentiary projection)

## Scope delivered

- Versioned contracts under `ArchLucid.Contracts/InfraEvidence/AttackerSecurityState*.cs` aligned with FND-156 symbolic-world field names (`known` / `missing` / `denied`, `met` / `unknown` / `not-met`).
- `AttackerSecurityStateTraceProjector` — maps stored `SecurityEvidencePathHopRecord` rows to transitions without inferring path feasibility or unioning principals.
- `IAttackerSecurityStateTraceQueryService` + scoped read through `ISecurityEvidencePathRepository`.
- API: `GET /v1/operational-security/paths/{pathId}/attacker-state-trace` (`AuthorizesExecution` is always false on the wire).

## Honest gaps (by design in slice 1)

- Entry and hop principals remain `unresolved` when hops lack `role-definition` evidence references; projection records `initial_principal_unresolved`, `hop_principal_unresolved`, and `identity_change_without_role_evidence` where applicable.
- FND-152 slice 1 adds deterministic transition evaluation; inventory-backed effective authorization and FND-153–155 validators remain open.
- FND-156 product/mode pipeline receipts still require FND-151–155 completion beyond this slice.

## Verification

- `AttackerSecurityStateTraceProjectorTests`
- `OperationalSecurityPathsControllerTests.GetAttackerStateTrace_returns_not_found_when_trace_missing`