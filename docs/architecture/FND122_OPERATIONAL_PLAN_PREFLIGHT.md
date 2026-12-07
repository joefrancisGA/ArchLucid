# FND-122 operational preflight and review

FND-122 separates a portfolio recommendation, evidence-ready review, advisory approval and independently observed execution. This slice implements the read-only preflight. It neither grants approval nor runs remediation.

## Current evidence boundary

The evidence custodian resolves a plan and exact dossier digest independently from the review request. The plan digest binds project and inventory snapshot, environment, dependency source and version, affected-service inventory, ordered stages, concrete remediation instance/finding/frozen-pattern/resource identities, prerequisites, validation and stop conditions, and recovery procedure. The dossier digest additionally binds all dependency, impact, owner policy, operating conditions, checkpoint and recovery evidence and effective per-stage policies. Changes require a new pin and preflight. Digests identify exact bytes and are not signatures or self-authorization.

Evidence has explicit scope, plan binding, observation and expiry. Missing, future, expired, contradictory or foreign evidence returns candidate advice with a discovery reason. The gate verifies all affected services at every stage using the existing FND-120 rule evaluator and a conservatively reviewed continuity assessment. The planned window comes from the ordered plan, not the historical observation window. No maintenance or freeze bypass is inferred from an empty/no-op stage. Operational preferences are shown but do not waive hard constraints. Every stage, including a pause, needs a distinct advance condition, stop condition, and either reviewed rollback or reviewed compensating recovery.

A pass only means eligible for independent human review before the first stage starts or evidence expires, whichever is earlier. It does not establish observed availability, live execution, safety outside modeled bounds, or authority to mutate a customer environment.

## Verification scope

Run the OperationalPlanPreflightTests and OperationalSafetyPolicyRulesTests suites. Required negatives cover changed plan or evidence, expired and future data, contradictory and foreign evidence, incorrect action order, overlapping stages, intermediate-stage freezes, missing assessments and unavailable recovery.

Offline assurance index: [FND122 offline slice](../assurance/FND122_OFFLINE_SLICE.md) (`fnd122-offline-assurance.yml`, JSON oracles, mounted instance-detail timing advisory HTTP).
