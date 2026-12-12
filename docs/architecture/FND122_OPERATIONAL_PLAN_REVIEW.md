# FND-122 advisory approval integration

[FND-122 preflight](FND122_OPERATIONAL_PLAN_PREFLIGHT.md) supplies an evidence-ready status, not approval. The host operational review authority uses the existing authenticated actor, active project and read/execute authorization policies. A separate trusted source must provide a current plan and independently established pin and verify the human's plan-specific permission. That source must independently authorize an incident and rationale reference for emergency review. There is no permissive default or raw dossier endpoint.

A plan owner can bind a step to a passed IE-13 preflight only when the stored finding, frozen pattern, target, inventory snapshot, scope and rowversion match. The binding pins the plan and dossier digest and is not replaceable in place. The existing approval route uses the operational review path whenever it sees this binding. It rechecks current authorization, evidence, policy, operating conditions, the latest materialized inventory and freshness before commitment. The current dossier and actor are checked again after audit. A separate reviewer is required. The existing repository transaction compares the rowversion and commits the approval and exact preflight evidence together. The plan is reported approved only when every current step has a matching atomic receipt. Partial per-step approvals are not portfolio approval.

Emergency review receives the same hard preflight and rollback/recovery checks. It does not permit skipping a freeze, missing evidence or a required reviewer. The durable audit records requests, denials, and incident and rationale references, while the atomic receipt records which exact authorization was committed. Audited intent alone is not approval. Audit failures fail closed.

Bound reviews are advisory-only. Legacy instance review remains unchanged for unbound preflight. A bound review never attaches its instance to a legacy wave or executes through a legacy route, and it never claims observed execution. No new public API, storage schema, cloud writer, worker permission or change to the existing central deny-unconfigured remediation authority is introduced.

## Activation boundary

The host uses the shared scoped evidence spool to read a current dossier from an independent custodian. It is off by default. The custodian is responsible for verifying the FND-119/120/121 sources, deriving the exact dossier pin, and confirming each plan-specific human grant before publishing. Neither a plan submitted for review nor an observer key can confer that authority.

- Configure `InfraEvidence:ReviewedOperationalPlans:Enabled` and an absolute `SpoolRoot`. Separately enable the exact `Scopes:{tenant:N}:{workspace:N}:{project:N}` and configure the custodian's distinct P-256 public key as `PublicKeyBase64` (DER SubjectPublicKeyInfo) and its `KeyId`. Do not put a signing private key in the host or grant it to the continuity, route-set or private-route observer.
- The administrator-controlled, read-only-to-the-host spool uses `{tenant:N}/{workspace:N}/{project:N}/{plan:N}.reviewed-plan.json`. Reuse the existing signed JSON envelope, with `KeyId`, base64 `Payload` and base64 `Signature`. The signed payload uses purpose `archlucid.infra-evidence.reviewed-operational-plan`, schema version 1, UTC issuance and expiry, the independently established pin, the matching dossier and exact actor/intent grants. Maximum validity is 30 minutes. The payload is camel case and represents each snapshot scope with `tenantId`, `workspaceId`, `projectId` and `snapshotId`. The standard plan and dossier hash calculation is unchanged.
- Grant only the exact delegated human JWT actor key `jwt:{identityTenant:D}:{objectId:D}`. V1 recognizes the existing `Prepare`, `Inspect` and `Approve` intents. It does not provide an emergency grant source. The mounted host and application still enforce the caller's existing policies, effective service policy pins, evidence safety and freshness, and separate plan owner and reviewer.
- Publish by atomically replacing the exact file. Withdraw it or disable the scope when authorization changes, and rotate the public key if the custodian's authority changes. The host re-reads the current file during the existing post-audit approval check. The spool is trusted current state, not an archive or an anti-rollback journal. Do not allow an untrusted writer or use a directory with links.
- No new HTTP route, publisher, signer, real grant, or deployment is provided. The preparation service is not exposed by a new route. Until a real reviewed dossier and grants are provisioned and the full workflow is exercised, this is a source adapter, not production activation. The unbound IE-13 path is unchanged.

## Next-step timing advisory

Instance detail reuses the signed dossier, its scoped inspect grant, current FND-120 policy pins and the stored step approval binding. It considers steps in plan order and advances past a step only when its verification is recorded. A pending step must have its exact recorded approval and independently signed rollback rehearsal. Its stage window, not the generic action receipt window, controls the timing advice. The server samples UTC after reading evidence and applies `[start, end)`. An unavailable binding or unverified evidence cannot establish readiness.

This readout does not change approval, dispatch or IE-13 behavior. The cutoff does not change completed-step records, evidence or read-only verification.

## Authenticated approval route verification

The [mounted HTTP regression](../../ArchLucid.Api.Tests/Security/SignedReviewedOperationalPlanSourceTests.ApprovalHttp.cs)
runs the existing versioned approval route, signed current-plan source, host review authority, and remediation instance
service in an in-process API host with synthetic bearer identities, project settings, inventory, audit, and storage.

- A separate reviewer with a current signed grant reaches one scoped atomic approval call. The submitted receipt binds the
  same plan, dossier, step, preflight snapshot and digest, frozen pattern version, reviewer, and rowversion. The resulting
  plan disposition is advisory. It neither records nor authorizes execution.
- Withdrawal of the signed file or expiration at the commit-intent audit boundary causes the existing HTTP operation to
  return a blocked result. The step remains preflight-passed, it receives no approval receipt, and the storage commit is
  never called. Expiration before review and a plan owner with an explicit signed approval grant also leave it unchanged.

This verifies the HTTP-to-storage-call behavior using an in-memory test repository, not the physical SQL transaction or
production custodian provisioning. The existing
[SQL approval repository test](../../ArchLucid.Persistence.Tests/InfraEvidence/SqlRemediationInstanceApprovalProvenanceTests.cs)
separately covers rowversion checks and transactional rollback on failed receipt insertion.
