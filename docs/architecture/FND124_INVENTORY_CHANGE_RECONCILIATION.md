# FND-124 infrastructure change ingestion and reconciliation

## Existing path and authority

The mounted source is the authorized Azure inventory capture path. Snapshot SQL already commits materialized capture and the scoped SecureNow analysis admission in the same transaction when durable recovery is enabled. The recovery job identity is tenant, workspace, project and immutable snapshot id. Existing lease and stage checkpoints drive restart recovery, bounded retry and terminal outcomes. This change does not add another queue or alter the materializer's behavior.

The IE-06 journal reads an existing scoped diff and verifies both bound capture headers before returning any rows. Its stable deduplication keys include scope, canonical subscription, exact prior and target observation ids, diff and persisted change id. The post-change snapshot id is the local resource observation version, not an Azure ETag. Source observation time and durable diff record time are distinct. A source observation without a timestamp remains unknown. The read does not drop tag changes or immaterial rows. Empty diffs retain an observation receipt with no change rows.

## Lost handoffs, order, and retries

The existing active-tenant, leader-elected SecureNow recovery worker also looks for missing admissions at most once per minute. The query only selects targets in an active project and exact tenant/workspace/project/subscription. It admits the most recent complete, successful materialized capture for each stream. Later or tied materialized captures prevent an older target from being treated as current. Partial or ambiguous latest evidence needs a new, trusted capture rather than inferred removal.

Repairs use the normal durable admission key and are inserted transactionally. Duplicate reads or restart do not produce another job or refresh an existing deadline, including terminal jobs. Repair inserts at most four rows per tenant sweep and yields when eight admissions are already pending. Each SQL pass is time-bounded. Failure to scan does not prevent the ordinary drain, and eligible missing admissions remain visible to the next sweep. Existing analysis backoff, fencing, deadline and attempt policy still apply. A terminal job is retained for diagnosis. A fresh authorized capture, rather than resetting a terminal job, establishes a new revision and analysis budget.

Every admission only refreshes evidence bound to a canonical capture. Neither a delivery nor a journal row changes inventory, proves effective state, overrides finding decisions, or performs tenant operations. Recorded IE-06 changes remain the audit evidence for both material and immaterial outcomes. If a delete notification is missed, a later independently collected complete capture and the existing diff can establish the removal. A partial capture cannot. The poll reconciles materialized inventory already in the catalog, not an Azure pull, and cannot attest to changes between observations when no later capture exists.

## Provider decision and verification

The existing durable SQL path, catalog audit and exact capture checkpoint are sufficient for this bounded delivery. Event Grid or Event Hubs would add a transport boundary without fixing an incomplete inventory capture. Revisit a provider adapter only with evidence of a latency, retention, throughput or completeness need that this path cannot meet; see [FND124 transport adoption gate](FND124_TRANSPORT_ADOPTION_GATE.md). Selective path/posture reassessment is FND-125.

The focused checks exercise scope denial, stable replay identity, reordered/partial evidence, and convergence on an independently specified inventory in the presence of a missed deletion. Disposable SQL verification checks the real admission query, restart, stale/partial/tied and foreign evidence, and backpressure without asserting a deployed result. No production settings or Azure resources are changed.
