# FND-126 posture baseline comparability

This is the proposed comparison contract and its offline acceptance slice. No product ledger, approval action, score, alert, or migration is introduced here.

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

Once FND-125 has an evidenced producer, bind these cases to real product outputs without importing the offline specification into the producer. Verify exact scope, transactional idempotency and conflicting replay on disposable SQL. Then prove authorized baseline adoption, immutable accessible history and common-version re-expression. FND-127 and FND-128 must preserve `unknown` and `incomparable` as distinct from recovery.
