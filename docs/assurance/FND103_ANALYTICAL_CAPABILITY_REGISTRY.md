> **Scope:** Shared, read-only capability declarations for the initial ArchLucid and SecureNow Azure slice. This is not evidence of engine execution, exhaustive product coverage, compliance or observed security outcomes.

# FND-103 analytical capability registry

## Responsibilities and ownership

| Existing source | Responsibility | FND-103 use |
| --- | --- | --- |
| Finding engine catalog, registration and held-check rules | Establish registered Authority engine identities and decide whether to invoke them | Keep the same engine type, scoped lifetime, dispatch and held-check ledger. The existing filtered policy gate supplies the effective policy fact. |
| SecureNow infrastructure-evidence registrations and Four Reality Drift | Use authorized inventory and scoped comparison evidence to evaluate defensive posture drift | Keep the same engine and behavior. Declare the qualified inputs used by this initial subset. |
| Audit evidence selector registry | Locate and extract evidence types | Do not treat selector descriptors or wildcards as analytical support. |
| Shared inventory and graph contracts | Carry canonical provider, resource type and scoped evidence | Use the existing `CloudProvider` and `AzureInventoryResourceRecord`. No new inventory, graph, evidence persistence or authorization boundary. |

The single `AnalyticalCapabilityRegistry` is constructed from opt-in metadata at the end of the existing application composition root. Each declaration binds to the actual registration's product, engine identity, engine contract revision and .NET module build ID. The module ID is an exact compiled identity for comparison, not an attestation. No analysis services are instantiated or invoked to query the registry. Startup rejects missing opted-in metadata, stale deployment declarations and duplicate or replaced registrations. Existing validation of other registered finding engines is unchanged.

## Initial Azure declarations

| Product and existing engine | Resource types | Security dimension | Required scoped evidence |
| --- | --- | --- | --- |
| ArchLucid Azure Inventory Security Baseline | Storage account | Data protection for the blob public access setting | Pinned inventory row and a verified explicit `allowBlobPublicAccess` observation. The effective data-protection policy gate must apply. |
| ArchLucid Azure Inventory Security Baseline | Event Grid topic and domain | Local authentication configuration | Pinned inventory row and the verified local-authentication setting as interpreted by the existing classifier. The effective Event Grid policy gate must apply. |
| SecureNow Four Reality Drift | Storage account and SQL logical server | Public network exposure drift | Verified scoped source-resource membership, current inventory row, interpreted public network access, and at least one valid comparison with intended, diagram or historical posture. |

These declarations represent the audited subset, not all checks or resource types the engines could execute. For example, the Authority classifier also contains other baseline checks not declared here. A known engine with no matching row is **unsupported by the current declaration**, not evidence that the deployed implementation cannot process the resource. Unknown engine, build, revision, input shape or predicate remain **unknown applicability**. A legitimately excluded resource is **not applicable** only when an explicit verified condition fails.

The input-projection schema version is separate from the engine revision and is **not** the ARM API version. A schema mismatch returns unknown. Applicability is separate from evidence availability. An applicable rule may have complete, missing, or unknown required evidence. Each required evidence group accepts any one independently verified alternative. A group is missing only when every alternative is confirmed absent. An omitted fact or evidence key means unknown, not false. Key aliases are normalized, and ambiguous duplicate observations fail closed. Callers must use their existing scoped projections and resolvers to establish the facts, not infer them from raw property presence or an LLM. No absence of findings is interpreted as evaluation.

## Updating the registry

1. Start with the actual registered engine, source code and existing independent fixtures. Verify provider/resource type, dimension, conditions and what qualifies as evidence.
2. Add or change an exact declaration beside the engine. Do not introduce wildcard support. Derive policy or scope facts from existing deterministic checks and the caller's authorized input. Do not return raw evidence or tenant details from the registry.
3. Bump the engine capability revision and separately update the declaration pin for changes in interpretation, support or prerequisites. Bump the input projection version when its evidence semantics change. Old pins are not silently upgraded. Pin the module build ID when exact binary matching matters.
4. Keep the normal scoped registration and verify the actual composition graph. Add compatibility, unknown-evidence and unregistered-capability negative controls before claiming broader support.

FND-104 owns scanning discovered resources and assigning coverage gaps. FND-105 owns presentation. This change does not alter either product's execution, findings, rollout or cloud state.

## Focused verification

The PR workflow requires actual passing executions from the registry, resolver, classifier, finding engine, drift and host composition suites. The registry truth table in `AnalyticalCapabilityRegistryTests` independently defines required evidence as collection **and** at least one verified source, with explicit absence distinct from no observation. Its registration and schema negatives verify that invalid, unmapped and conflicting inputs cannot imply support. `AnalyticalCapabilityCompositionTests` uses the existing registration root with both real engine types and compares the same Azure resource under two distinct product declarations. Its missing, duplicate and replacement cases exercise the deployment seam without executing engines or contacting Azure.

The interpretation sources at the pinned baseline are the [Authority classifier](https://github.com/joefrancisGA/ArchLucid/blob/14bc40c9c58e24fb8337d66dd3b0d59acd85cef8/ArchLucid.ArtifactSynthesis/Classifiers/AzureInventorySecurityBaselineClassifier.cs) and the [SecureNow drift analyzer](https://github.com/joefrancisGA/ArchLucid/blob/14bc40c9c58e24fb8337d66dd3b0d59acd85cef8/ArchLucid.Application/InfraEvidence/SecureNowArchitect/FourRealityDriftAnalyzer.cs).

## Verified engineering closeout

[#8420](https://github.com/joefrancisGA/ArchLucid/pull/8420) delivered the
shared registry and the five explicit declarations listed above. The
[original hosted log](https://github.com/joefrancisGA/ArchLucid/actions/runs/46168956338/job/141052758788) pins checkout
`9f47e0f536f9d151df782e73523be7091341b62e`. The
[integration log](https://github.com/joefrancisGA/ArchLucid/actions/runs/46214805546/job/141196345513) pins
`a020f536584715a96809d317e303c2a54f34e613`. In each, the focused
test gates recorded 17 Core, 21 classifier, 18 Application, and 91 host
composition passes, with no failures or skips. The durable evidence for
these runs is the hosted job logs and executed-test gate results, not an
independently retained TRX archive.

At closeout master `fdb1517768fb26a113f19c1e74e11a9d5a2738e5`, the capability contract,
registry, and core and composition registry tests match the integration
checkout. Both shipped declaration files extract the same observed
evidence keys into constants without changing the five rules. The
two scoped engine registrations and their service lifetimes remain
present. Later evidence-authority and coverage work changed adjacent
implementation and composition. The old hosted result is not a new
certification of the current whole host.

A local scoped Release harness passed six registry and registration
negative-control tests with no skips against prebuilt dependencies. The
two inspected host bootstrap source differences from those dependencies
were unrelated service registrations and a namespace import. A broader
local host rerun did not complete (exit 137). This is supplemental
evidence, not a replacement for a current integrated host build.

The closure covers the delivered registry and its five declared Azure
resource/dimension pairs only. It does not establish engine execution
against customer data, exhaustive support, or absence of findings.
FND-104's gap detection, FND-105's presentation and FND-106's escalation
remain separate. Expand declarations alongside separately verified engine
coverage, with the existing version and evidence prerequisites.
