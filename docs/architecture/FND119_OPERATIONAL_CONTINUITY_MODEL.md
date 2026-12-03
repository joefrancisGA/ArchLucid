# FND-119 scoped operational continuity model

This application-layer bridge reuses the FND-117 pinned graph, the FND-118 scoped assessment, and the existing FND-123 operational impact evaluator. It executes read-only counterfactuals against a frozen modeled service. It cannot grant permission, mutate a customer's environment, or establish observed post-change availability.

## Inputs and evidence

- A previously authorized graph and assessment must match their tenant, workspace, project, service, environment, source version and observation interval. The receipt is server-owned, independently verified and time-bounded. The graph by itself is not a grant, route, condition or failover observation.
- A change names the exact native relationship, dependent and external control identifier. Identity changes remove one independently identified grant contribution, not a principal, role or every consumer of an identity. Network changes remove one observed attachment or DNS dependency contribution, not the shared endpoint.
- Required groups come from checked quantities of actual dependencies. A conditional group needs a checked active condition. Multiple alternatives are not counted as dependable merely because a graph declares them. Exercised failover, sufficient capacity and accounted-for alternatives are required for a complete modeled verdict. Unknown routes remain unknown.
- The optional outage-count and recovery-time objectives are pinned with their own evidence ID. A recovery-time target is reported as unverified because this monotone graph model does not predict duration or estimate availability percentages.

## Output

The result compares the same baseline with each individual action and, if selected, all actions together. It reports affected recorded services, current evidence IDs, bounded new outages among modeled critical services only, and whether a pinned outage-count objective is exceeded, unknown or within the modeled bound. Cycles terminate and do not imply that a standby works. The structured result, Mermaid and Markdown share one projection. There is no global completeness, customer-policy, approval or execution result.

## Verification and boundaries

The focused source-backed Release harness exercised 17 cases with zero failures, including exact grant isolation, one-at-a-time versus combined impact, cascades, a cycle, missing or conflicting dependencies, and wrong tenant/workspace/project/version/environment/window and stale or future receipts. The direct tests use the actual shared impact evaluator rather than duplicating it.

This base slice does not provision an observer or storage, expose operator input as evidence or add a hosted API or UI entry point. Product callers must provision and prove the exact purpose-bound receipt and use their existing authorization and seal gates. The existing Azure public ingress and DNS preview routes are unchanged. Organizational policy configuration, approvals, independent calibration and live staging remain separately governed.
