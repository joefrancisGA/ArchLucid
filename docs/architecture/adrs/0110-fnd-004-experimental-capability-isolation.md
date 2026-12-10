> **Scope:** ADR 0110 — FND-004 experimental capability isolation (inert gate).

> **Spine doc:** [`START_HERE.md`](../../START_HERE.md).

# ADR 0110: FND-004 experimental capability isolation

- **Status:** Accepted
- **Date:** 2026-12-10

## Context

2.0 experiments must stay **disabled by default** with a fail-closed path before any optional feature-flag evaluation. A November 2026 draft ([`docs/adr/FND-004-experimental-isolation.md`](../../adr/FND-004-experimental-isolation.md)) introduced [`ExperimentalCapabilityGate.cs`](../../../ArchLucid.Core/Configuration/ExperimentalCapabilityGate.cs), but FND-004 remained on the active backlog and no production call site wires the gate.

**Must preserve:** [`FeatureManagementAuthorityPipelineModeResolver.cs`](../../../ArchLucid.Host.Core/Authority/FeatureManagementAuthorityPipelineModeResolver.cs) defaults SQL async authority **on** when its legacy flag section is absent. UI build-time toggles in `archlucid-ui` are not server authorization.

## Decision

Accept **`ExperimentalCapabilityGate`** as the canonical **inert** helper for future 2.0 capabilities, with evaluation order:

1. Caller-supplied `globalEnabled` (default **false** at future call sites).
2. Emergency `killSwitch` (caller-supplied; takes precedence).
3. Caller-supplied `tenantAuthorized` (must not be derived from client input).
4. Explicit capability allowlist (`ArchitectureAnalysisV2`, `SecurityEvidenceV2`, `ExtensionDiscoveryV2`).
5. Existing [`IFeatureFlags`](../../../ArchLucid.Core/Configuration/IFeatureFlags.cs) `Experimental2:{capability}` only after all prior gates pass.

Static regression guards live in `scripts/tests/test_fnd004_experimental_isolation.py` and workflow [`.github/workflows/fnd004-experimental-isolation.yml`](../../../.github/workflows/fnd004-experimental-isolation.yml).

**Explicit non-decisions:** no new production call site registers a 2.0 capability through this gate in this closeout; no change to legacy authority pipeline defaults; extension manifests ([ADR 0109](0109-fnd-003-extension-plugin-sdk-manifest.md)) cannot authorize execution without separate host wiring and grants.

## Trade-offs

**Gains:** One documented evaluation order and CI-guarded source shape before any experiment ships; kill switch precedes provider lookup in code.

**Sacrifices:** Gate presence does not enforce isolation until every execution boundary calls it; static Python tests can drift if the C# file is refactored without updating guards.

## Constraints

- FND-003 manifests and UI flags must not bypass this gate at runtime when wired.
- Queued work must re-check gates at execution time (future requirement when wiring).
- No customer-visible 2.0 capability is enabled by accepting this ADR.

## Expected impact

**System.** Future experiments have a single helper and test harness; composition root unchanged.

**Security.** Fail-closed ordering is codified; unknown capabilities return false without calling the flag provider.

**Operations.** `ArchLucid:Experimental2:KillSwitch` is named as the configuration key constant; operational runbooks remain product-specific until wiring.

**Teams.** Wiring the gate at execution boundaries is a separate implementation task per capability.

## Consequences

- **Positive:** FND-004 engineering row may close at the inert-gate + static-guard scope.
- **Negative:** No end-to-end proof that experiments are isolated in production — no call sites yet.
- **Follow-up:** Wire gate at boundaries; add adversarial tenant tests when enabling each capability; audit grant changes.