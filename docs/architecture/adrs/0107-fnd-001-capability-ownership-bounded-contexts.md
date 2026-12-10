> **Scope:** ADR 0107 — FND-001 capability ownership and bounded contexts (documentation decision).

> **Spine doc:** [`START_HERE.md`](../../START_HERE.md).

# ADR 0107: FND-001 capability ownership and bounded contexts

- **Status:** Accepted
- **Date:** 2026-12-10

## Context

[FND-001](../FND-001_CAPABILITY_BOUNDARIES.md) proposed five logical ownership contexts for ArchLucid 2.0: architecture intelligence, SecureNow defense, shared evidence, governance, and a future remediation/verification executor. The repo already enforces a **four-capability** deployment map (`platform`, `authority`, `infra-evidence`, `governance`) in [`PRODUCT_BOUNDARIES.md`](../PRODUCT_BOUNDARIES.md) and [`data/product-capability-map.json`](../data/product-capability-map.json), with architecture tests and namespace ratchets.

Without an explicit crosswalk, engineers could treat the five named contexts as a second registry, or assume FND-195 replaceable units ([`MODULAR_DEPLOYMENT_REVIEW.md`](../MODULAR_DEPLOYMENT_REVIEW.md)) close the ownership question. They do not: FND-195 names swap surfaces; FND-001 names **who may decide what**.

Related accepted decisions that this ADR must not contradict:

- [ADR 0037](0037-tenant-isolation-without-rls-defense-in-depth.md) — database-per-tenant; scope guards in the image.
- [ADR 0082](0082-decision-grade-provenance-fail-closed.md) — finding provenance is fail-closed in application code.
- [ADR 0104](0104-securenow-in-tenant-deployment.md) — one release image set until a superseding ADR.
- [ADR 0106](0106-securenow-reachability-verdicts-from-evidence.md) — customer-facing verdicts are code-owned, not model-owned.

A November 2026 source map in FND-001 anchored boundaries to concrete types. That pass is refreshed on 2026-12-10 in the same document; it is file-level evidence, not a runtime certification.

## Decision

**Accept** the five FND-001 ownership contexts, the eight cross-context invariants in FND-001, and the following **capability crosswalk** as the single normative story for 2.0 planning. The four OP-01 capabilities remain the **only** executable registration and route-gate registry; FND-001 contexts are logical boundaries layered on top.

| FND-001 context | Primary OP-01 capability | Secondary / shared responsibility |
| --- | --- | --- |
| ArchLucid architecture intelligence | `authority` | `platform` for tenancy and delivery ports used by runs |
| SecureNow defense | `infra-evidence` | Must not depend on authority internals without Core/Contracts ports ([`PRODUCT_BOUNDARIES.md`](../PRODUCT_BOUNDARIES.md)) |
| Shared evidence | Cross-cutting | Evidence identity and provenance rules apply in `authority`, `infra-evidence`, and `governance`; no fifth capability or duplicate evidence authority |
| Governance | `governance` | Approvals and audit decisions; does not discover vulnerabilities or mutate infrastructure |
| Remediation / verification (future) | `infra-evidence` (today’s remediation-instance surfaces) + `governance` (approvals) | No autonomous production executor is authorized by this ADR; typed proposals remain disabled-by-default until FND-007/008/014/015 and explicit governance contracts land |

**Invariant adoption:** The eight numbered invariants in FND-001 are **normative** for new 2.0 design and contract work (FND-002 onward). They do not retroactively reclassify shipped 1.0 behavior; any gap is tracked as contract or enforcement work, not as silent permission to bypass governance.

**Explicit non-decisions (unchanged by acceptance):**

- No new runtime dependency, schema migration, public API, or enabled autonomous remediation path.
- FND-002 through FND-015 JSON/schema PRs remain a separate staged integration per [`FND-001-015_INITIAL_INTEGRATION_REVIEW.md`](../FND-001-015_INITIAL_INTEGRATION_REVIEW.md).
- Closing FND-001 does **not** close FND-197 catalog cut or FND-200–FND-204 evidence-bound closure pilots.

## Trade-offs

**Gains:** One vocabulary for “who owns this decision” across ArchLucid and SecureNow; clear denial that manifest promotion approval equals arbitrary remediation authority; a stable handoff for versioned cross-product contracts without inventing a parallel capability registry.

**Sacrifices:** Five logical contexts on four capabilities require readers to use the crosswalk table; shared evidence stays a **responsibility** rather than a deployable module, so some files will legitimately touch multiple capabilities until FND-002 defines envelopes. Acceptance is documentation-only, so teams do not get new CI enforcement from this ADR alone.

## Constraints

- Preserve INV-006 and OP-01/OP-04 controller assignment; unmapped controllers remain fail-closed.
- Preserve ADR 0104 single-image deployment and ADR 0037 tenant catalogs until superseded.
- Tenant boundary enforcement remains defense-in-depth (analyzers, scope providers, tests); analyzer exclusions documented in FND-001 remain limitations, not proof of isolation.
- Product-neutral ports for cross-capability data must continue to land in Core/Contracts per existing boundary tests.
- FND-001 acceptance does not authorize comprehensive master CI, automatic merges, or production configuration changes.

## Expected impact

**System.** New 2.0 proposals must cite a FND-001 context and map to an OP-01 capability before adding controllers or Application namespaces. Cross-product contracts (FND-002+) must preserve tenant scope and the observation → approval → execution separation.

**Security.** Default deny for production mutation and “no AI prose as execution authority” are documented product invariants; implementing autonomy still requires FND-010 and governance adapters with adversarial tests, not schema-only PRs.

**Scalability / reliability / cost.** No change to host count, SQL catalog layout, or Azure spend. Logical boundaries may slow speculative cross-capability refactors until ports exist, which reduces accidental coupling at the cost of short-term integration friction.

**Teams.** Architecture and SecureNow engineers share one ownership doc; GTM/owner live-evidence rows stay on the GTM backlog. FND-002 owners can start schema fixtures on an isolated branch without reopening FND-001.

## Consequences

- **Positive:** FND-001 engineering row may close; PRODUCT_BOUNDARIES and FND-001 stay linked; MODULAR_DEPLOYMENT_REVIEW correctly treats FND-001 as broader than FND-195.
- **Negative:** Remaining seams (mixed graph versions, no universal EvidenceRef envelope, promotion vs remediation authority) stay open until FND-002+; documentation debt if code drifts without updating the FND-001 source map.
- **Follow-up:** Execute FND-002 versioned contracts on an isolated branch; refresh FND-001 source anchors when material seams move; do not mark FND-002 production-ready on JSON Schema validation alone.