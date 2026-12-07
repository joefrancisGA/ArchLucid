# FND-133 authenticated shadow cohort

This follow-up supplies the read-only evidence adapter and a one-pass shadow observer. It does not enable either source, provision keys, schedule a worker, expose an endpoint, or change the dispatcher. An operator can use the observer only through a separately approved invocation that establishes the exact project and supplies the cohort targets. No app settings or deployment configuration are introduced by this change.

## Evidence custody

An approved change authority and an independent deployment observer must supply separately signed v1 payloads. Both sign the exact tenant, workspace, project, alert, service, resource, change, and revision. Approval supplies explicit notice classification, the complete approval set, revocation status, and the policy pin. Deployment evidence binds the applicable approval receipt and deployment generation. Receipt freshness and valid-until dates are checked against the current clock. Approval envelopes are limited to 15 minutes and deployment envelopes to one hour. Missing or failed authentication cannot authorize a coalescing preview.

Each role uses the existing administrator-owned signed spool convention under its own section, `InfraEvidence:MaintenanceShadowApprovals` or `InfraEvidence:MaintenanceShadowDeploymentEvidence`. Both the role and exact project must be enabled separately before their evidence can be read. The existing verifier validates the envelope with the configured project public key. The configured approval and deployment public keys must differ. The fixed suffixes are `.maintenance-approval.json` and `.maintenance-deployment.json`. No private signing keys, external credentials, or destination data belong in the application.

## Controlled observation

1. Verify the scoped FND-133 SQL custody rehearsal and the independent signature and cohort cases before enrolling a project.
2. Authorize one test project, the two producer roles and a bounded allowlist of alert/change revisions. Record a fixed UTC observation start before exercising ordinary delivery. Each pass accepts at most 32 distinct alerts and has a 15-second budget. It examines only attempts in the observation window, which may not start more than 24 hours before a pass.
3. In the authorized invocation, compare each shadow prediction with its already-recorded ordinary delivery attempts. Revisit the same targets through the due time and exercise revocation, stale evidence, restart and ordinary-delivery failure. Record incomplete passes, missing attempts and failed attempts separately. A missing attempt is not proof of deferral and a failed attempt is not proof of successful delivery.
4. Require observable successful ordinary delivery for all protected test notices and zero protected coalescing predictions. Include at least one eligible low-severity notice and one each for critical and mandatory notice, window overrun, revocation, and verified recovery. The observer reports evidence only. A passing controlled observation does not authorize activating real deferral.

## Offline enrollment manifest

`tests/assurance/fnd133/cohort-enrollment-manifest.json` pins allowlisted target identities and expected pass semantics for policy-pin drift against a stored shadow ticket. `GovernedMaintenanceShadowTicketBinding` classifies whether a `WouldCoalesce` preview may be treated as authorized when the effective policy pin no longer matches durable ticket custody. This manifest does not enable production enrollment.
