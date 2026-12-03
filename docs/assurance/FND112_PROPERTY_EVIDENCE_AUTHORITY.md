> **Scope:** FND-112 source precedence for authorized and pinned property assertions. This is not a contradiction detector, a cloud probe, or an effective-reachability assessment.

# FND-112 — property evidence authority

## Decision contract

FND-103's analytical capability registry answers whether a registered engine understands a property and has its required inputs. It does not tell callers which source can establish a particular assertion. The new evidence authority registry uses that existing registry and its exact engine release, module build, evidence schema, applicability, and evidence checks. It reuses project/snapshot binding, evidence fingerprint and provenance types. The existing composition root publishes one immutable rule set for both products; it does not activate the engines to answer lookups.

A lookup pins the authority policy revision and targets one canonical resource identity, provider/resource type, property, assertion state (desired, observed, effective), evidence plane, and instant. Both capability facts and source receipts must carry the exact authorized snapshot fingerprint and resource identity. Source receipts must also match the assertion. The receipt adapter must already have established provenance, collection permission, completeness, and the applicable time interval. A rule pins the source identity, receipt schema version, expected provenance kind, active period, maximum evidence age and precedence. Age limits are eligibility checks, not evidence that a state persisted between observations. AI inference cannot be registered as factual authority. No receipt is read or fetched by this registry.

Only eligible sources are ranked. A stale or out-of-scope source cannot influence the outcome. A stronger eligible source wins over a weaker one; equal top-ranked disagreement stays unresolved, and matching top-ranked values retain all eligible references. An ambiguous duplicated receipt cannot resolve a claim. Unknown rules, missing eligibility inputs, and old/new schema or policy mismatches do not produce a negative assertion. Finding severity is not part of the contract. Unresolved responses carry a reason without assertion values or receipt references.

## Registered policy revision 1

| Product evidence projection | Azure resource | Observed control-plane property |
| --- | --- | --- |
| Scoped extractor resources | Storage account | `allowBlobPublicAccess` |
| Scoped stored inventory | Storage account or SQL logical server | `publicNetworkAccess` |

These entries are bound to the existing engine evidence keys and projection schemas. The initial policy is active from 2026-11-29 UTC, with a conservative one-day eligibility ceiling, and still requires an explicit applicable interval from the verified receipt. These are configuration observations only. No built-in rule promotes an account's flag to the effective exposure of a container, treats intended configuration as observed, or assumes that missing or unauthenticated evidence means false.

## Use and verification boundaries

Consumers must bind their normalized receipts to the authorized resource and snapshot, and persist or retain the exact policy revision used for a historical decision. They must not substitute the current policy, current provider state, or unverified adapter values during replay. New source declarations should follow independently reviewed provider semantics and use a new revision when interpretation changes.

Focused tests cover precedence, equal-priority disagreement, agreeing sources, source-receipt identity, permission/provenance/completeness, age and validity boundaries, schema/build drift, assertion semantics and plane, policy revisions, and tenant/workspace/project/snapshot/fingerprint/resource isolation. Composition checks exercise the exact metadata for both real product registrations without cloud calls.

FND-113 and FND-114 own production normalization, contradiction detection and reconciliation. This change adds the shared registry and registered contracts; it does not reroute current product conclusions, activate a provider workflow, or claim coverage for every provider or resource.

## Verified engineering closeout

[PR #8471](https://github.com/joefrancisGA/ArchLucid/pull/8471) delivered the shared registry and the initial Azure Storage account and SQL logical-server observed control-plane rules. Its [implementation revision](https://github.com/joefrancisGA/ArchLucid/commit/9c97c906b47c28cf10d555ea4b6ba4cd173ea30a) reported 36 passing focused Core checks, two passing product-registration composition cases, and analyzer-enabled Release builds of Core, Application and Host.Composition with no warnings or errors.

At [the closeout revision](https://github.com/joefrancisGA/ArchLucid/commit/d5d47f48a63ca7e2a5958f634925fcf7e141a7eb), seven changed implementation and test files matched byte for byte. The one changed composition file retains the same authority-registry registration. Its additions register the separate reconciliation and contradiction services. This closeout reuses the recorded build and test evidence and does not claim a new execution.

This verifies source precedence, scope, eligibility and unresolved outcomes for the registered properties only. It does not establish effective reachability, activate a live collector or change deployed conclusions. Later provider and property declarations, normalization (FND-113), reconciliation (FND-114) and adjudication (FND-115) remain separate.
