> **Scope:** Contributor — engineering closeout for FND-151 attacker state trace slices 1–3 on master.

# FND-151 engineering closeout — attacker security state trace

**Status:** Engineering **closed** for slices 1–3 (contracts, projector, query service, scoped read API, inventory integration tests, JWT HTTP integration).

## Shipped

| Slice | Delivered |
| --- | --- |
| **1** | Versioned `AttackerSecurityState*` contracts; `AttackerSecurityStateTraceProjector`; `IAttackerSecurityStateTraceQueryService`; `GET /v1/operational-security/paths/{pathId}/attacker-state-trace` |
| **2** | `AttackerSecurityStateTraceQueryService` over inventory RBAC hops (scope mismatch → null); transition / feasibility / authority stack exercised in query tests |
| **3** | `AttackerSecurityStateTraceHttpTests` on Jwt-local host for all five `GET …/attacker-state-*` routes on inventory fixtures; **404** when path missing |

Evidentiary reads only: wire payloads pin **`AuthorizesExecution: false`** (controller + HTTP tests).

Slice docs: `FND151_SLICE1_ATTACKER_STATE_TRACE.md`, `FND151_SLICE2_QUERY_SERVICE_INVENTORY_INTEGRATION.md`, `FND151_SLICE3_ATTACKER_STATE_HTTP_INTEGRATION.md`.

## Verification (representative)

- `AttackerSecurityStateTraceProjectorTests`
- `AttackerSecurityStateTraceQueryServiceTests`
- `OperationalSecurityPathsControllerTests.GetAttackerStateTrace_returns_not_found_when_trace_missing`
- `OperationalSecurityPathsControllerTests.GetAttackerStateTrace_returns_ok_without_authorizing_execution`
- `AttackerSecurityStateTraceHttpTests`

Scoped filters:

- `FullyQualifiedName~AttackerSecurityStateTraceProjector|FullyQualifiedName~AttackerSecurityStateTraceQueryService` (`ArchLucid.Application.Tests`)
- `FullyQualifiedName~AttackerSecurityStateTraceHttp` (`ArchLucid.Api.Tests`)

## Owner / follow-on (not engineering-closed here)

- SQL-backed path seeding in integration tests (slice 3 remainder).
- Live Entra effective authorization and capability lifetimes outside materialized snapshots (FND-152 long-form and GTM/owner work).
- Promotion or `AuthorizesExecution: true` on attacker-state surfaces.