# FND-185 / FND-186 — AI exposure remainder (after 2026-12-08 slice)

**Scope:** Tracks what is still open on the SecureNow AI agent exposure plan after classifier UI tags and hub `aiWorkloadExposure` (read-only binding).

## FND-185 — AI workload classification

| Item | Status |
| --- | --- |
| `AzureAiWorkloadClassifier` + tests | Shipped ([#10158](https://github.com/joefrancisGA/ArchLucid/pull/10158)) |
| Resource explorer **AI workload** `StatusTag` | Shipped (this slice) |
| Resource hub kind tag | Shipped (this slice) |
| Data-flow stage parity test (classified types resolve a stage) | Shipped (this slice) |
| Explorer list API `aiWorkloadKind` on `CloudResourceSummary` | Shipped (this slice) |
| Persisted workload tag column on `CloudResourceIdentities` | **Open** — optional SQL polish; list API classifies from `resourceType` |
| ML workspace data-flow stage parity | Shipped (Transform stage in `AzureInventoryDataFlowStageResolver`) |
| Explorer prefers API `aiWorkloadKind` over client re-classify | Shipped (this slice) |

## FND-186 — Workload identity binding

| Item | Status |
| --- | --- |
| `AzureAiWorkloadIdentityBinder` + tests | Shipped ([#10158](https://github.com/joefrancisGA/ArchLucid/pull/10158)) |
| Hub `aiWorkloadExposure` (kind + `usesIdentity` on snapshot) | Shipped (this slice) |
| `GET …/snapshots/{id}/ai-workload-identity-bindings` (snapshot-derived list) | Shipped (this slice) |
| Persisted binding table (materialized rows) | **Open** — list API reads snapshot relationships; engines unchanged |
| Entra companion expansion | Shipped — `MemberOf` group node ids on binding + hub exposure when identity is an Entra principal node (fail-soft; empty when companion absent) |

## Other AI exposure rows (unchanged)

| ID | Engineering |
| --- | --- |
| **FND-187**–**191**, **192** | Closed — see plan closeouts |
| **FND-193** | Oracle shipped; matrix expansion only if new exposure kinds; **GTM live dogfood** is owner-only |