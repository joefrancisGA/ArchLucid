# FND-126 posture baseline comparability

This page describes the comparison contract, its offline acceptance cases, and the product boundary for explicit SecureNow baseline adoption.

## Compare sealed observations, not delivery receipts

- **Scope** is the authenticated tenant, workspace, project, product, and exact monitored boundary. Reuse typed scope and authorized source resolution. A revision of the monitored boundary is not portfolio deterioration. Ordinary growth inside an unchanged boundary is real inventory change, but new assets and changes on continuing assets should be attributed separately.
- **Observation** references the canonical sealed capture and its effective time, evidence and coverage. Event receipt identity and recording time are provenance, not evidence of effective state. A replay of the same scoped capture under the same projection, with unchanged evidence and outcome, is idempotent. A second payload for that key is a conflict, not last-write-wins. A legitimate correction appends a separately sealed observation with an explicit supersession link and retains its predecessor.
- **Projection** pins the score model, effective comparison policy, stable exposure identity, asset-criticality method and coverage semantics. IDs must resolve to exact historical versions. The same capture can have multiple separately pinned projections. A change in projection is not a state transition. Re-express both original sealed captures on a common authorized projection when the original evidence is sufficient. Retain the original results, provenance and comparison method.
- **Exposure** is a scope-bound scenario and affected asset identity resolved by the canonical contracts, not a path ID, display name or fuzzy finding match. Retain every supporting citation and path. Count only one exposure for those paths, retaining distinct assets and scenarios separately. Conflicting claims for the same canonical exposure remain unresolved. Reuse [risk semantics](../adr/FND-012-risk-exposure-semantics.md) and [finding identity](../adr/FND-006-finding-identity-deduplication.md). Do not sum ordinal severities.

## Decision boundaries

| Pair | Decision |
| --- | --- |
| Different authorized scope or monitored boundary | Incomparable scope, with no delta or cross-scope reconciliation |
| Different model, policy, identity, criticality method or coverage semantics | Incomparable projection, with no observed deterioration or recovery claim |
| Exact replay of the same capture and projection | Duplicate, with no new observation or second exposure count |
| Conflicting sealed content for the same capture and projection | Integrity conflict, with no replacement or delta |
| Missing, contradictory or incomplete coverage for either side | Unknown, with no zero-valued score, recovery or removal inferred |
| Different captures with a nonlater effective time | No forward transition. Preserve for historical review with their original effective times |
| Compatible, fully supported observations at increasing effective times | Comparison eligible. Compute only a supported change and attribute the affected exposure |

Eligibility does not itself produce a score, approve the baseline, establish causality or allow action. A later re-acceptance is a separate authorized decision referencing an exact sealed observation. Preserve each earlier acceptance and the deterioration measured against it so adoption cannot erase history. Reuse [historical evidence retention and pinning](../architecture/HISTORICAL_ANALYTICAL_REPRODUCIBILITY.md). No automatic baseline reset or implicit use of a current model when a historical version is unavailable.

## Evidence and next gate

The offline cases run alongside the [independent FND-129 replay](FND129_CUMULATIVE_POSTURE_REPLAY.md). They pin the expected comparison outcomes and overlapping-exposure behavior using synthetic identifiers. The existing fixture bytes, candidate receipts and promotion decision are unchanged. This does not exercise a writable ledger, product projection, authenticated access or replay against real historical data.

**Hosted SQL evidence (2026-12-06).** The [focused Actions job](https://github.com/joefrancisGA/ArchLucid/actions/runs/47603609572/job/145937158771) checked out [`cd54a8b49c6953265ccf31722c11e563aef0d008`](https://github.com/joefrancisGA/ArchLucid/commit/cd54a8b49c6953265ccf31722c11e563aef0d008) (PR #9706). The verified [TRX artifact](https://github.com/joefrancisGA/ArchLucid/actions/runs/47603609572/artifacts/15974097207) contains 22 passing application cases in `journal.trx` (including all five upstream capture cases), two passing ledger cases in `sql.trx`, and one passing [FND-129 receipt-to-ledger replay](FND129_CUMULATIVE_POSTURE_REPLAY.md#securenow-receipt-to-ledger-sql-evidence) in `fnd129-replay.trx`, with no failures or skips. The artifact is retained until 2026-12-13. Its ZIP SHA-256 is `55761b6a1d2d63c101a24e504c6647f072872e600a364918f12011af1e956416`.

The adoption case ran the production repository on disposable SQL Server. Retrying the replacement returned the same designation and preserved its original actor, notes and timestamp. The prior designation remained readable and scoped history contained exactly two designations.

**Ledger format 2 (engineering).** New `PostureObservations` appends bind `Format: 2`, structured `Comparison` axes (`ScoreModelId`, `ComparisonPolicyId`, `ExposureIdentityId`, `CriticalityMethodId`, `CoverageSemanticsId`), receipt `Binding` pins, and per-exposure `ScenarioId` (`securenow.intended-reachability`). Severity and asset criticality persist only when evidenced; otherwise comparability treats missing severity as unknown for paired deltas, not a default high. Format 1 rows remain readable; comparability uses legacy SHA placeholders for them.

**Live staging verification remains pending (owner / GTM).** Once a reviewed build can be deployed and staging is ready, use an authorized test project with a prior accepted baseline. Adopt the same eligible replacement observation twice through the authenticated operator flow. Verify the same baseline ID in both responses, exactly one replacement, and the prior designation still visible in history. The disposable SQL result does not prove deployment or UI-to-API behavior.

## Explicit SecureNow baseline adoption

The existing authorized `POST /v1/infra-evidence/azure-inventory/baselines` accepts an optional `SecureNow-Posture-Projection` request header for a **Security** designation. Pass the snapshot ID as usual and set the header to the exact 64-character SHA-256 projection of the receipt-backed observation being accepted. It is not a request to choose the latest projection or to derive a new one. The normal `BaselineId` result identifies the adopted designation. The authenticated subject is recorded for posture adoption, not the request body's `DesignatedBy`. Requests without the header keep the existing inventory-metadata behavior and do not adopt a posture observation.

A missing, incomplete, mismatched or out-of-scope observation cannot create a designation on this path. SQL commits the actor/time designation and its evidence binding together. Repeating adoption of the exact scoped observation returns the original designation, including after another observation has been accepted. It does not change the original actor, notes, effective time or previous history. Different eligible observations have separate designations. This remains separate from any release acceptance, remediation approval, or alert delivery.

The product path can use receipt-backed observations from full recomputation and does not require FND-125 selective execution. The focused SQL lane requires the exact adoption case and retains the original ledger and replay checks.

The Infrastructure Overview confirmation sends only the selected snapshot and Security kind with the exact projection header. The browser proxy forwards the header only for that baseline POST and requires participant authentication instead of shared credentials. The UI deliberately omits `DesignatedBy`, so a missing projection cannot fall back to ordinary inventory metadata. The action is offered only to Execute-authority operators, and the API still authorizes the request. A confirmed designation refreshes only the selected scope and subscription; retrying uncertainty uses the same observation.

## Read-only operator preview

SecureNow Infrastructure Overview offers an on-demand exposure comparison for a selected subscription. The first-party `GET /v1/infra-evidence/azure-inventory/posture-preview?subscriptionId=...` uses the inventory controller's existing scoped Standard-tier and read-authority boundary. It is not a published SDK operation. The subscription selector samples the latest 25 inventory captures. The comparison uses the latest unambiguous accepted designation as of the server clock, and looks back 90 days for observations. A newest observation older than 45 days does not support a change count.

The view shows at most eight recent complete observations from a bounded sample. It does not imply that a full history was read or that all displayed observations use the same projection. The latest incomplete or incompatible observation is never skipped to present an older comparable one. An exact zero is a known net count and can coexist with newly exposed assets. Missing evidence or a different projection produces no change count. Counts are distinct intended-exposure assets, not risk scores or proof of observed traffic. The entire preview is read-only; common-version re-expression, deployed evidence, alerts and promotion remain separate.
