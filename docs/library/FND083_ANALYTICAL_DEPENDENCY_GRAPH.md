> **Scope:** Contributor reference for the shared Authority and SecureNow dependency graph and recovery boundaries. This does not enable the protocol or define an operating policy.

# FND-083 analytical dependency graph

Authority formerly described its checkpoint prerequisites in the recovery loop. SecureNow had a different list where an absent stage witness could look like an inapplicable branch. The shared planner validates each topology, traverses dependencies in order, and binds an exact witness for each required output. An unknown change invalidates the wider known graph. A missing prerequisite blocks its dependents, not the independent stages.

## Boundaries

| Pipeline | Registered graph | Publication boundary |
| --- | --- | --- |
| Authority | Context, graph, findings, then one decision/artifact/publication unit | Existing transaction rechecks the effective inputs and locks the exact upstream checkpoint references before atomically sealing and publishing. Agent handoff remains a separate idempotent side effect keyed by the published manifest. |
| SecureNow prelude | Scoped prior-snapshot selection and authorized diff/audit fan-out | The verified target, prior observation, diff, and applicable audit outputs bind the pinned plan. |
| SecureNow full | Privilege, reachability, toxic combination, capability-flow, shared-control, drift, ranking, cut points and routing | Exact output witnesses and upstream checkpoint references are rechecked before the scoped job receipt is completed. |
| SecureNow carry-forward | Verified compatible unchanged-capture source, then target drift, ranking, cut points and routing | The prior source stays immutable. The coordinator revalidates the source and current target before completing the receipt. |

Enabled stage versions bind the authorized project and execution ID, graph definition, effective local inputs, and exact upstream version, output, and fence. The fence prevents a replaced attempt from looking unchanged even if it returned the same output reference. The topology version changes with its declared edges. Unregistered stages and cycles do not get reusable versions. Inapplicable branches are excluded by the pinned branch definition. No iteration across graph stages is supported. An engine with internal iteration remains one bounded stage.

The planner reuses the existing FND-075 leases, deadlines and attempts and FND-076 exact input policy. It adds no API or database schema. Graph-protocol SecureNow stage checkpoints retain an exact output witness for scoped path/hop, ranking, cut-point, or routing data. Legacy stage payload and final job receipt shapes remain compatible. A stale or corrupt checkpoint does not prove completion. Authority may replan an unsealed run under its existing fences. SecureNow will not replace a pinned target plan in place. Start a fresh authorized target capture when a target plan becomes stale.

## Audit and recovery

An append-only `Analysis.DependencyCheckpointRecorded` event is committed with each new graph-bound successful checkpoint. It records the scoped execution, graph version, effective input witness, separately named input digests, upstream checkpoint witnesses, output witness, fence and disposition. Current attempts log stable decisions and reasons, including downstream blocks, without logging provider text or raw evidence. Existing stage failure and job status contracts remain authoritative for coverage reporting. A recompute cannot turn incomplete evidence into a clean result.

## Rollout and rollback

The [focused rehearsal workflow](../../.github/workflows/fnd083-audited-lineage-rehearsal.yml) exercises real disposable SQL checkpoint and audit transactions. It also runs the SecureNow recovery session against those repositories for full recompute and carry-forward, resuming with observation enabled and enforcement off. It checks stage decisions against legacy reuse, unchanged checkpoint versions, references, attempts and fences, and the final legacy-format job receipt. The Authority shadow case uses the real recovery pipeline with synthetic stages and test storage to check publication sequencing. These are not a deployed API/worker, a real inventory run, or staging rollout evidence.

1. Keep the existing durable Authority/SecureNow and FND-076 dependency-aware settings scoped to the environment being evaluated. The two new flags default off.
2. Set `AnalysisExecution:ObserveAnalyticalDependencyGraph=true` in a scoped rehearsal. Compare `Decision` with `LegacyReuse` in `Analysis dependency decision` events. Shadow does not change the checkpoint digests, stage order or publication decisions.
3. Inspect full and carry-forward cases, a ranking-only change, partial evidence, dependency failures and redelivery. Confirm graph mode can verify all required artifacts and does not accidentally start a legacy neighborhood recompute.
4. Drain active analysis work before changing the active protocol. Enable `AnalysisExecution:EnableAnalyticalDependencyGraph` only for the intended deployment scope. For SecureNow, the selected protocol is pinned when the job is admitted; changing the flag does not reinterpret an existing admission on the same binary.
5. Roll back by disabling graph admission and draining graph work on compatible binaries. Retain checkpoint and audit history. Do not backfill witnesses for older results or overwrite completed snapshots.

### Isolated deployment observation rehearsal

Use a designated non-production API and Worker pair, a dedicated synthetic project and a database/queue isolated from other deployments. Record both image revisions, the synthetic input revision and the test window. Confirm both hosts are on the intended configuration. This rehearsal leaves `AnalysisExecution:EnableAnalyticalDependencyGraph=false` for both cohorts.

1. With observation off, run the synthetic full-recompute, carry-forward and partial-identity cases. Repeat with observation on and equivalent pinned inputs in fresh scoped runs. Redeliver a completed stage through the normal recovery path in each cohort. Do not overwrite or share checkpoint state across the cohorts.
2. Compare results by logical stage, not generated run IDs. Require the same disposition, publication order and count, and legacy receipt shape for the matching inputs. Within each exact redelivery, require the persisted stage version, output reference, attempts and fence to remain unchanged. Compare observation decisions with actual legacy reuse. A partial-identity result must remain incomplete in both cohorts.
3. Retain scoped pass/fail case results and allowlisted reason codes. A missing comparison, unexpected checkpoint write, diagnostic sink error or publication difference is not a pass. Restore the observation setting and retain ordinary audit history. No finding, customer payload or token belongs in the release evidence.

Use the [staging packet contract and comparator](../runbooks/ISOLATED_STAGING_BUYER_FND083.md#fnd-083-observation-packets) to compare the normalized observations without sending staging data to CI.

The [disposable SQL result](https://github.com/joefrancisGA/ArchLucid/actions/runs/46882457795) is the engineering baseline, not evidence that this deployed rehearsal ran.

## Verified engineering closeout

The shared graph and its Authority and SecureNow consumers shipped in
[#8358](https://github.com/joefrancisGA/ArchLucid/pull/8358).
[Hosted rehearsal 46882457795](https://github.com/joefrancisGA/ArchLucid/actions/runs/46882457795) tested the pull-request
merge checkout `ae1e413e2c85eca07c05717344cff3ac1f589662`. The
[retained TRX](https://github.com/joefrancisGA/ArchLucid/actions/runs/46882457795/artifacts/15610520528) matched its published
ZIP digest `sha256:bed6f4253c886413d8a9f6cabfa8e1ac2caf499efd4352d79b074dbeb70fbab9`.
All four results passed with no failures or skips:

- Atomic commit and rollback of Authority and SecureNow checkpoint and audit lineage.
- Authority shadow with unchanged checkpoint versions and publication order.
- SecureNow shadow redelivery on the full-recompute branch.
- SecureNow shadow redelivery on the carry-forward branch.

This records the tested engineering scope, not a hosted result for later
ranking-only and partial-identity test additions, a deployed API/Worker
observation, or release qualification. The [staging verifier](https://github.com/joefrancisGA/ArchLucid/pull/8899)
is delivered. [G-OPS-11](../go-to-market/GTM_BACKLOG.md#engineering-adjacent-items-requiring-owner--human-execution)
tracks the approved non-production target and the observed result. Leave graph
enforcement off for that exercise. This closeout does not alter runtime, flags,
or evidence requirements for FND-075, FND-076, FND-084 or FND-086.

## Deferred work

FND-084 adds independently verified semantic early stopping. FND-085 optimizes retention and storage. FND-086 validates narrower reuse for changed inventory and negative dependencies against full recomputation. FND-083 does not infer that a changed resource cannot create a new path. Changed or unverifiable inventory still uses the appropriate safe wider recompute or an explicit coverage failure.
