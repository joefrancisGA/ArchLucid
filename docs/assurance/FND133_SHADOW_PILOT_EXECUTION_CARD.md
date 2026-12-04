# FND-133 shadow pilot execution card

**State: prepared, not enrolled or activated.** This card grants no operational authority. The dispatcher stays on ordinary delivery and the observer is read-only. Start with [the authenticated cohort design](https://github.com/joefrancisGA/ArchLucid/pull/9345). The parent change and its SQL custody proof must be verified before enrollment.

## Before the operator schedules a one-pass observation

Record the exact tenant, workspace, project, UTC start and stop, alert/change/revision allowlist, exact source revision, and signed approval of the planned observation. Name the operator and reviewer. Assign independent owners and record their public key fingerprints. Do not copy private keys or credentials into the evidence record.

| Owner to assign | Receipt or artifact | Preflight |
| --- | --- | --- |
| Approved change authority | Approval receipt for exact alert, resource, change and revision | Verify the complete approval set, notice classification and policy pin, current revocation result, project signature and no more than 15 minutes' validity. |
| Independent deployment observer | Deployment receipt for the same scope and revision | Bind the exact approval receipt and deployment generation. Require an independent key and no more than one hour's validity. |
| Pilot operator | Time-bounded read-only cohort and ordinary delivery attempt records | Authorize one project only. Confirm administrator-owned storage, distinct keys and an exact allowlist of at most 32 alerts. Cap each pass at 15 seconds. |
| Independent reviewer | Disposition and retained artifact references | Verify named scope, signature and SQL custody cases actually executed and passed. If a result is disabled, skipped, missing, stale or not tied to the tested revision, leave enrollment on hold. |

## Shadow acceptance and stop conditions

1. Start recording ordinary delivery before the first observer pass. Include one eligible low-severity notice and cases for critical and mandatory notices, window overrun, verified recovery, and revoked or stale approval. Capture delivery attempt IDs and terminal outcomes in the same project and time window.
2. Check predictions before and at the next due time. For revocation, first observe an eligible shadow case, revoke the approval with the named authority, then ensure a fresh pass no longer treats it as eligible. Repeat after an observer restart. Do not suppress or delay an ordinary notice to manufacture a negative case.
3. Stop on cross-project or receipt mismatch, a protected delivery failure, any predicted protected coalescing, stale or unreadable evidence presented as current, or exhaustion of the authorized window or budget. Leave the dispatcher unchanged. Do not count absent delivery data as success or failure. Retain the failed or incomplete evidence for review.
4. Require zero protected coalescing predictions, confirmed ordinary delivery for every protected example, and understandable outcomes for the eligible, revoked, due, and verified-recovery cases. If those conditions hold, the reviewer can recommend a separate promotion decision. This pilot cannot turn on deferral.

## Hosted custody status

The latest reviewed [custody revision](https://github.com/joefrancisGA/ArchLucid/commit/f947599b898a5e763a07ab3b014d224f9e5e4351) changes only the shadow journal and review. A focused local xUnit harness ran 22 cases with zero failures or skips, including three supplemental cases: a scheduled notice that becomes critical produces exactly one readable terminal record across repeated checks, and default or non-UTC completion timestamps do not consume the write-once slot. The same three cases failed against the pre-fix review and journal sources (`ac28a52da9a96c81b257b822641735e804170169`). This was a scoped component proof against a test audit store, not SQL or delivery evidence.

The [hosted rehearsal for the reviewed revision](https://github.com/joefrancisGA/ArchLucid/actions/runs/47372028144) was canceled. No `fnd133-maintenance-shadow-trx` artifact was retained. The [superseded rehearsal](https://github.com/joefrancisGA/ArchLucid/actions/runs/47362796958) was also canceled without an artifact. SQL custody remains unverified. Before enrollment, require a retained artifact from the exact selected revision showing all 19 shadow cases executed and passed and the exact `Concurrent_shadow_rehearsals_record_one_due_ticket_and_one_completion_across_restart` SQL case executed and passed, without skips. A missing artifact or a workflow-level status is not a substitute.

## Related evidence decisions

- **FND-131 temporal producer.** `ProvisionedDependencyIdentityBindingSource` checks exact provisioned bytes and active read authority and returns explicit binding lease expiry. That expiry limits the dependency identity binding. It is not the validity interval of a retained path relationship or inherited control. Before wiring one resource, require an authenticated assertion that binds the same project, snapshot, path and hop or control, resource identity and deployment generation, exact receipt, and explicit effective interval. Read authority must still hold after I/O. Capture time cannot supply the interval.
- **FND-110 correction approval.** The [correction history branch](https://github.com/joefrancisGA/ArchLucid/commit/442776588ef3084b60f9a1abb37a6f59c9fb3a4f) separates the verified correction record from current approval. The SQL campaign archive is evidence of replay execution, not approval or revocation. No current authority implementation was found for both `ReadApprovedHistoryAsync` and `ReadApprovedSuccessorAsync`. Before registration, require a current project-scoped grant and revocation source that binds the exact campaign, predecessor, successor and both digests and stays current across the read boundary. An archived correction alone continues to confer no successor authority.
