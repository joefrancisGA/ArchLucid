# FND-120 governed operational safety policy

This is a versioned advisory policy, not remediation authorization. It uses the existing tenant settings table and AdminAuthority boundary. It adds no approval, Azure mutation, automatic change, new settings database, or dependency on the FND-119 hosted evidence workflow.

## Scope and version

Tenant administrators can read or replace the current project default, or pass an exact `serviceId` to read or replace one service override. The tenant/workspace/project comes from the authenticated request, never the body. Read `expectedRevision` from GET, then send it with the replacement policy in PUT to `/v1/admin/settings/operational-safety`. `none` denotes no override. A stale revision returns conflict, never a last-write-wins overwrite. An empty policy object is a new revision with all configurable values unset. Unknown/malformed stored bytes cannot become defaults that authorize anything.

For durability the SQL compare-and-exchange locks the exact key; it commits its required audit event in the same transaction. Reads bypass cross-request caches and resolve the project and service settings in one authoritative statement. Hosts without a transactional settings provider allow conservative reads but do not accept policy writes. The key hashes scope and exact service identity and the compact profile fits the existing value column. The history of configuration edits is retained in the normal project audit stream.

## Rules

| Setting | Unit and precedence |
| --- | --- |
| Critical service | Project or exact-service critical classification can add a critical classification, not downgrade a modeled critical service. |
| Critical outage count | Nonnegative count. The stricter project/service bound wins. Missing is unknown, never zero or approval. |
| Availability | Minimum whole basis points from 0 to 10,000. Stricter minimum wins. |
| Downtime | Maximum seconds. Stricter maximum wins. |
| Maintenance and freeze | Explicit UTC half-open intervals at whole-second precision, at most four per layer per kind. Maintenance windows intersect; freezes combine and cannot be waived by the service layer. A schedule with no remaining permitted time is infeasible. |
| Operational risk tolerance | Explicit ordinal ceiling Low/Moderate/High/Critical. Stricter ceiling wins. No probability or estimated loss is inferred. |
| Staffing | Minimum available operators. Stricter minimum wins. Preference to use a staffed window is separate. |
| Rollback readiness | Tenant policy may require verified rollback for every change. Modeled disruption, high risk or material uncertainty requires verified rollback even if an override says false. |
| Reversibility and staffing preferences | A service preference takes precedence over a project preference and cannot turn a hard failure into a passing result. |
| Nonwaivable limits | This preview cannot authorize a change. The rules reject attempts to inject non-schema settings or waive the built-in rollback obligation. |

A signed continuity assessment pins the full effective settings and contributing revisions once and includes the snapshot, fingerprint, and per-scenario constraint outcomes in the existing Markdown report. It does not make a signature an authorization. Snapshot replay revalidates the fingerprint and exact scope/service and does not reread a newer policy. Earlier saved snapshots and sealed source evidence are unchanged. The fingerprint is an integrity binding, not an authorization or signature.

Planning evidence is explicitly separate from the graph's observation window. The current workbench supplies no planned window, measured downtime, projected availability, staffing confirmation, risk classification or verified rollback. Those configured constraints remain unknown rather than silently passing. Independently established facts can be evaluated by the shared deterministic evaluator. No duration or availability forecast is fabricated. FND-121 consumes the policy for portfolio selection; FND-122 owns execution approval and rollback gates.

Signed FND-119 continuity attestations may optionally include the same `OperationalSafetyPlanningFacts` record at the attestation root. The reader rejects malformed intervals or contradictory package/attestation copies and passes valid facts into the continuity policy appendix. This does not authorize execution.

## Verification boundary

Focused policy tests exercise default/explicit zero, precedence, schedule conflicts and freezes, independent planning evidence, replay, scope checks, validation, hard constraints versus preferences, and nonwaivable behavior. Settings tests exercise the revision comparison, bounded persistence, and required audit ordering. The current API and SQL checks must be reviewed independently of direct model tests and FND-119's hosted evidence.

## Verified mounted closeout

The [corrected hosted run](https://github.com/joefrancisGA/ArchLucid/actions/runs/47306284917) built the API test project in Release and ran `Policy_overrides_require_admin_scope_revision_and_durable_audit` once on disposable SQL. Its TRX records one pass and zero skips. The mounted case covers authorized project and service settings, rejection of stale revisions and unauthorized changes, scope isolation, and the required durable audit. The [existing OpenAPI refresh](https://github.com/joefrancisGA/ArchLucid/actions/runs/47306333901) completed successfully following the build correction in [#9300](https://github.com/joefrancisGA/ArchLucid/pull/9300).

This closes the mounted settings and audit slice. It is not a receipt for all policy outcomes with independent planning evidence. Unverified end-to-end constraint evaluation remains active, and this policy still cannot authorize an operational change.

## Engineering closeout (2026-12-07)

Delivered engineering scope — settings receipt, policy-evaluator JSON oracle, dual-product mounted policy appendix, and planning-facts attestation path — is recorded in [FND120 engineering closeout](../assurance/FND120_ENGINEERING_CLOSEOUT.md). The active **FND-120** technical backlog row was removed; operator admin UI for settings remains a separate product track.
