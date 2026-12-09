# FND-185 / FND-186 — AI exposure remainder (optional follow-ups)

**Engineering closeout:** [`FND185_FND186_ENGINEERING_CLOSEOUT.md`](FND185_FND186_ENGINEERING_CLOSEOUT.md) (2026-12-08).

**Scope:** Optional polish only — not required for FND-187+ path engines or operator inspect surfaces.

**Status (2026-12-08):** All items below are **shipped**. No open optional engineering work remains on FND-185 or FND-186. GTM live validation (demo SQL, subscription dogfood) is owner-tracked separately.

## FND-185 — AI workload classification

| Item | Status |
| --- | --- |
| `AzureAiWorkloadClassifier` + tests | Shipped ([#10158](https://github.com/joefrancisGA/ArchLucid/pull/10158)) |
| Resource explorer **AI workload** `StatusTag` | Shipped (this slice) |
| Resource hub kind tag | Shipped (this slice) |
| Data-flow stage parity test (classified types resolve a stage) | Shipped (this slice) |
| Explorer list API `aiWorkloadKind` on `CloudResourceSummary` | Shipped (this slice) |
| Persisted workload tag column on `CloudResourceIdentities` | Shipped — migration **458**; materialize upsert + explorer prefers stored `AiWorkloadKind` with `resourceType` fallback |
| ML workspace data-flow stage parity | Shipped (Transform stage in `AzureInventoryDataFlowStageResolver`) |
| Explorer prefers API `aiWorkloadKind` over client re-classify | Shipped |
| Resource hub snapshot bindings panel | Shipped |

## FND-186 — Workload identity binding

| Item | Status |
| --- | --- |
| `AzureAiWorkloadIdentityBinder` + tests | Shipped ([#10158](https://github.com/joefrancisGA/ArchLucid/pull/10158)) |
| Hub `aiWorkloadExposure` (kind + `usesIdentity` on snapshot) | Shipped (this slice) |
| `GET …/snapshots/{id}/ai-workload-identity-bindings` (snapshot-derived list) | Shipped (this slice) |
| Persisted binding table (materialized rows) | Shipped — migration **459**; materialize writes rows; list API reads table when rows exist, else binder fallback |
| Entra companion expansion | Shipped — `MemberOf` group node ids on binding + hub exposure when identity is an Entra principal node (fail-soft; empty when companion absent) |
| Persist Entra group ids on materialized binding rows | Shipped — migration **460**; materialized list API fast path preserves `entraDirectGroupNodeIds` |

## Other AI exposure rows (unchanged)

| ID | Engineering |
| --- | --- |
| **FND-187**–**191**, **192** | Closed — see plan closeouts |
| **FND-193** | Oracle shipped; matrix expansion only if new exposure kinds; **GTM live dogfood** is owner-only |