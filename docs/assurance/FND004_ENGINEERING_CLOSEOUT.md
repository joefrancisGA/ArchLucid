> **Scope:** Contributor-reference engineering closeout for **FND-004** experimental capability isolation on `main`. Not buyer copy. Production call sites stay disabled.

# FND-004 engineering closeout

**Closed:** 2026-12-10  
**Scope:** Inert `ExperimentalCapabilityGate` helper and static Python regression guards. No production call sites enabled.

## Delivered

- [ADR 0110](../architecture/adrs/0110-fnd-004-experimental-capability-isolation.md) (**Accepted**).
- `ArchLucid.Core/Configuration/ExperimentalCapabilityGate.cs` (pre-existing; now accepted as canonical inert gate).
- `scripts/tests/test_fnd004_experimental_isolation.py` and `.github/workflows/fnd004-experimental-isolation.yml` (`workflow_dispatch` only; PR and push triggers stay in `ci.yml`).

## Not claimed

- Universal live kill switch across all domains.
- Change to legacy SQL async authority pipeline default-on behavior.
- End-to-end isolation of any shipped 2.0 capability (none wired).

## Follow-up

- Wire gate at each execution boundary when enabling `ArchitectureAnalysisV2`, `SecurityEvidenceV2`, or `ExtensionDiscoveryV2`.
- Adversarial tenant and kill-switch tests at integration scope.