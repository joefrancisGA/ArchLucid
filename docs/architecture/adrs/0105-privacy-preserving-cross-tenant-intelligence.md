> **Scope:** ADR 0105 — Reconcile cross-tenant pattern intelligence with the current tenant isolation and deployment architecture.

> **Spine doc:** [`START_HERE.md`](../../START_HERE.md).

# ADR 0105: Privacy-preserving cross-tenant intelligence and tenant-originated contributions

- **Status:** Proposed — owner authorized reconciliation and backlog registration on 2026-12-03; acceptance of the revised data-flow and publication contract remains subject to owner review.
- **Date:** 2026-12-03
- **Supersedes on acceptance:** [ADR 0031](0031-cross-tenant-pattern-library.md) for the contribution, aggregation and publication architecture; retains its privacy floor and consent/withdrawal obligations.
- **Preserves:** [ADR 0037](0037-tenant-isolation-without-rls-defense-in-depth.md), [ADR 0103](0103-securenow-in-tenant-collection-agent.md) and [ADR 0104](0104-securenow-in-tenant-deployment.md). Does not reopen their accepted isolation or no-egress decisions.
- **Source:** [AQ-018](../QUESTIONS_AND_ANSWERS.md#aq-018--privacy-preserving-cross-tenant-security-intelligence).

## Context

ADR 0031 established optional, affirmative opt-in sharing of coarse architecture patterns with a minimum five distinct contributing tenants, restricted aggregate projections and withdrawal within 24 hours. Its historical SQL RLS and central batch extraction assumptions predate ADR 0037, which establishes database-per-tenant production isolation and expressly rejects reinstating SQL RLS. The latter is authoritative for tenant storage and access.

The owner subsequently proposed deriving generalized security patterns within each tenant and having a tenant-scoped job originate the contribution. Direct customer/resource identifiers, including IPs and names, are excluded even at the cost of reduced analytical utility. The objective extends the pattern library to security intelligence, not raw evidence sharing, cross-tenant querying or unrestricted model training. Distinctive metadata and topology patterns may still reveal a tenant; removal of identifiers alone is insufficient.

ADR 0104 explicitly keeps in-tenant SecureNow findings and inventory inside the customer tenant, permits generic support telemetry only on separate explicit opt-in, and prohibits UHG outbound telemetry. ADR 0103's customer-owned collection handoff serves the individual tenant's product operation, not shared intelligence. Neither handoff access nor telemetry consent grants permission to contribute intelligence.

Source review identified `PatternInsightsService`, `IPatternInsightAggregateRepository`, `DapperPatternInsightAggregateRepository` and `PatternInsightsController`. The service uses a minimum contribution count of five and the SQL read path filters aggregate rows by that count. These are reuse candidates, not evidence that tenant-scoped publication, provenance, consent, inference protection or withdrawal work end to end.

## Decision

Adopt the following reconciled design **subject to acceptance**. Existing ADR 0031 privacy commitments remain binding; ADR 0037 and ADR 0104 are not weakened. No transfer or deployment change is authorized by publishing this proposal.

### Contribution and isolation

- Hosted SaaS retains `SystemWithPerTenantCatalogs`, trusted scoped routing, typed tenant context, authorization and defense-in-depth under ADR 0037/INV-001. Never restore RLS or use a shared product catalog as the privacy mechanism.
- Derive coarse, typed, versioned pattern contributions inside the originating tenant's authorized processing boundary. Prefer the owner's tenant-originated job/push model using a narrowly authorized workload identity; for hosted deployments, a logically tenant-scoped job uses only that tenant's catalog. Reuse existing job, scope, audit, manifest and pattern contracts where suitable. Central aggregate processing must not directly traverse private tenant catalogs; no cross-tenant product repository or broad collector credential is permitted.
- Keep collection separate from core product analysis. Contribute only explicitly approved metadata: coarse resource/service classes, generalized relationship motifs, coarse vulnerability/remediation categories and bounded outcome indicators. Do not export raw manifests, findings, documents, prose, resource IDs, names, IPs, URLs, exact timestamps, credentials, unreviewed hashes of identifying values, or rare combinations that defeat minimization. A hash of sensitive content does not make it anonymous. Unknown schema fields fail closed. Review the exact allowlist and coarsening rules before enabling a contribution.
- Use authenticated, scoped, replay-resistant contribution intake with server-side consent validation, schema/version checks, bounded per-tenant contributions, deduplication, rejection logging without sensitive payloads and a narrowly restricted aggregate staging store. Store only the opaque/internal attribution necessary for distinct-tenant counting, withdrawal and integrity checks, segregated from published data. Treat this attribution as confidential, not anonymous.
- The aggregator publishes only approved aggregate projections. Reuse the existing PatternInsights contracts/read model where compatible, with explicitly authorized system-plane projection access and no direct or indirect access to foreign tenant data. Validate the SQL connection routing, aggregate ownership, vertical authorization and API response shape. No interactive cross-tenant SQL fan-out, foreign-tenant drilldown or access to individual contributions. Separate writer, publisher and consumer capabilities.

### Consent and deployment boundaries

- Retain **affirmative opt-in, default OFF**. Separate the authorized controller's shared-intelligence contribution decision from ordinary product use and support telemetry. Keep consent purpose, scope, schema version, effective time, actor, status and durable audit. Verify applicable contract/DPA authorization. Deny export/ingestion/publication when consent or deployment eligibility is missing, withdrawn, stale or contradictory. Mere platform access is not consent.
- Ordinary hosted customers may decline or withdraw without buying dedicated infrastructure or losing core tenant-private security analysis. Preserve ADR 0031's opt-in-only shared-guidance eligibility unless the owner separately approves a change; do not make basic tenant privacy a premium entitlement.
- On withdrawal, stop new collection/export and intake immediately upon the effective change; tombstone the contribution identity/epoch, prevent replay or resurrection, invalidate affected publication/cache versions and remove contributions from publishable aggregates within the existing **24-hour** commitment. Fail closed for affected publication while a safe rebuild cannot be established; do not serve stale affected projections or caches as current. Handle retry, concurrent consent changes, backups/restoration and retained audit under approved retention rules. No claim that already downloaded reports or previously trained models can be retroactively erased; this design does not authorize training.
- **InTenant SecureNow:** preserve ADR 0104's no outbound inventory/finding/product-data policy and UHG no-telemetry policy. The new intelligence egress remains disabled; ordinary generic support-telemetry opt-in does not enable it. A future generic InTenant contribution path requires explicit owner approval of a separate, narrowly scoped amendment to ADR 0104, customer authorization and deployment-specific security/legal review. No connection or outbound dependency is added to disconnected/air-gapped deployments. Customer-approved signed offline intelligence updates may be evaluated separately; no phone-home or outbound collection is implied.

### Aggregate privacy and analytical integrity

- Preserve a minimum of **five distinct eligible tenants** per published cohort as the existing absolute floor (or higher approved/contractual threshold); do not count repeated observations as distinct tenants. Five is not a guarantee of anonymity. Require allowlisted coarse cohorts, sparse/rare-pattern suppression, bounded tenant influence and protection against overlapping-cohort, temporal differencing, auxiliary-information and membership inference. Evaluate coarsened/banded counts, controlled release cadence, query/release limits and tenant-level differential privacy only where a documented threat model and utility evaluation justify them. Do not expose exact counts or freely slice cohorts where that would defeat privacy; preserve public API compatibility through a reviewed evolution plan rather than silently mislabel a band as an exact count.
- Preserve nightly bounded aggregate publication from ADR 0031 as the default, with immediate invalidation when withdrawal or other material trust changes require it. Use immutable versioned aggregate publications, consent and policy epochs, and evidence of eligible distinct-tenant support; atomically publish only validated projections. Avoid unrestricted interactive queries over staging or raw contributions.
- Learned patterns are candidate advisory intelligence. Validate generalization, applicability, poisoning resistance, bias and regression performance independently using synthetic/reference cases or explicitly authorized tenant-local evaluation. No shared pattern may override tenant-specific evidence, mandatory security controls, authorization or decision/commit gates. Publish versioned guidance with support/coverage limitations; never imply current tenant exposure or proven remediation effectiveness from peer adoption alone.
- No external data sale, unrelated secondary use, model training/fine-tuning, or new outbound customer data classes are authorized. Require a separate accepted decision, explicit purpose-specific consent, review of privacy risks and legal terms for any such expansion.

## Trade-offs

Tenant-local coarsening and tenant-originated contributions reduce raw data movement and eliminate the need for broad central private-catalog access. They sacrifice detailed topology, precise incident attribution, rare-pattern utility and some speed of learning. Suppressing small and overlapping cohorts reduces useful coverage for niche sectors; that limitation must be shown honestly rather than relaxing the privacy floor. Separate staging and publication identities, consent epochs and withdrawal invalidation add operational work, but reduce cross-tenant blast radius and improve auditability.

Retaining nightly publication controls cost and repeated-query inference opportunities, at the expense of freshness. Immediate fail-closed invalidation can temporarily withhold aggregate guidance while rebuilding. Stronger privacy methods can reduce signal utility and require measurement; their adoption and parameters are not silently decided here. Retaining a no-egress deployment option reduces the reach of shared learning but preserves accepted regulated-customer boundaries.

## Constraints

ADR 0037 remains the normative production storage and authorization architecture. ADR 0103/0104 remain normative for existing collector handoff, in-tenant hosting and outbound restrictions. No RLS reinstatement, broad private-data fan-out, new raw evidence export or hidden cross-tenant authority is permitted. The ADR 0031 minimum distinct-tenant threshold, default-off consent, restricted projection and 24-hour withdrawal commitment cannot be weakened by implementation convenience. Actual legal/DPA terms and applicable regulatory obligations require appropriate review; this is an engineering design, not a legal determination.

Reuse current PatternInsights, scope, authorization, job, audit, policy and evidence infrastructure; verify actual existing contracts before adding components. Keep new sharing disabled until the applicable decision, implementation, privacy threat model, customer authorization and independent regression evidence are accepted. Respect the owner-designated release branch and bounded verification budget; do not dispatch comprehensive master CI or authorize production mutation.

## Expected impact

**System:** one reconciled contribution and aggregate publication contract across the eligible hosted product lines, without changing the underlying product evidence handoff or isolation topology. **Security:** demonstrable rejection of unauthorized, identifying, stale or withdrawn contributions; aggregate-only access; suppression of sparse cohorts and independently tested inference resistance. No absolute anonymity claim. **Operations:** observable consent epoch, eligible-cohort count, publication freshness, rebuild/withdrawal latency and blocked-publication status without exposing individual tenants to consumers. **Cost:** measure tenant-local extraction, contribution validation, aggregate rebuild and privacy-control cost; retain bounded scheduled work and avoid live multi-catalog fan-out. **Teams:** platform and security reviewers own shared publication boundaries; tenant/job owners own scoped derivation and consent; product/assurance reviewers own advisory promotion and independent privacy tests.

## Acceptance and implementation sequencing

1. **FND-181:** reconcile accepted decision scope and define/verify tenant-local contribution, identity, consent, egress and withdrawal contracts.
2. **FND-182:** implement or harden the existing aggregate read/publication path, cohort and inference protections, projection/cache invalidation and fail-closed withdrawal lifecycle.
3. **FND-183:** independently verify privacy, authorization, withdrawal, poisoning resistance, no-egress behavior and pattern validity; require negative controls, representative fixtures and scoped release evidence before enabling.

The owner must review the revised contribution architecture, the exact allowed signal categories and any proposal to permit Generic InTenant intelligence export. The default recommendation is to preserve no-egress under ADR 0104. The existing k=5 floor is unchanged; stricter thresholds, differential privacy parameters and API count-shape changes require evidence and appropriate approval. No customer data transfer, implementation or operational rollout is implied by acceptance of documentation alone.

## Consequences

Preserve ADR 0031 and ADR 0037 as immutable historical decision records; the index links this proposed successor without rewriting accepted text or prematurely changing status. If accepted, ADR 0105 supersedes the contribution/aggregation portions of ADR 0031 and retains its protection requirements. ADR 0037, ADR 0103 and ADR 0104 remain accepted and in force. Link TB-880's existing pattern-library work to FND-181–183, preserving its original identity. Reconcile buyer-facing claims and DPA documentation only after appropriate review; no new guarantees until verified.

## Related

- [ADR 0031](0031-cross-tenant-pattern-library.md)
- [ADR 0037](0037-tenant-isolation-without-rls-defense-in-depth.md)
- [ADR 0103](0103-securenow-in-tenant-collection-agent.md) and [ADR 0104](0104-securenow-in-tenant-deployment.md)
- [Tenant isolation defense in depth](../../security/TENANT_ISOLATION_DEFENSE_IN_DEPTH.md)
- [DPA template](../../go-to-market/DPA_TEMPLATE.md#10-cross-tenant-patterns-opt-in)
- [Active technical backlog](../../ACTIVE_TECHNICAL_BACKLOG.md)
