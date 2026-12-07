> **Scope:** Contributor assurance for scoped SecureNow capture reuse and a synthetic paired recomputation harness. This is not a live rollout approval or a claim of production engine equivalence. **Engineering row closed:** [FND086 engineering closeout](FND086_ENGINEERING_CLOSEOUT.md); isolated pilot proof → **G-OPS-18** only.

# FND-086 negative dependencies and incremental recomputation

An empty path result records a search, not an absence of dependencies. A later resource, edge, permission, or identity change may introduce a result that had no prior path row to invalidate.

## Reuse boundary

The versioned SecureNow coordinator reuses paths only when the diff is complete and empty, both scoped snapshots are eligible, and its prior output witness still matches the succeeded job. The new schema-3 receipt also binds the whole authorized capture domain. That witness includes tenant/workspace/project, subscription, capture/collector versions and method, resource and relationship cardinalities, inventory content hash, and completeness metadata. The path configuration and engine build continue to be bound separately. Snapshot IDs and capture time bind the execution, but time alone does not make two fresh, otherwise identical domains different.

A changed inventory, mismatched capture contract, unknown scope or collection method, incompatible receipt, or missing output cannot carry forward an old positive or negative result. When dependency-aware reuse is on, a journal delivery that is not whole-scope and whose diff summary matches that delivery uses neighborhood recompute. Neighborhood failure, a missing summary, or a whole-scope receipt still uses full recomputation. An incomplete or stale target stays ineligible for decision-grade completion. Schema-2 receipts and earlier results are preserved but cannot authorize reuse. A fresh successful computation creates a new schema-3 receipt. This tightens versioned carry-forward only and does not expand the legacy [SA-13 neighborhood mode](../library/SECURENOW_INCREMENTAL_INVALIDATION.md).

## Run the paired shadow check

The versioned case format is `reviewed_synthetic` only. Supply separate before and after capture IDs in the same scope, immutable engine revisions, capture, collector, policy and configuration versions, explicit completeness, and a roster of scoped queries. Each domain includes its entire vertex and edge inventory and declared control state, even when no query yielded a path. Edges cannot cross domain boundaries. No live inventory, credentials, or engine endpoint is used.

```bash
python3 scripts/assurance/verify_incremental_equivalence.py \
  --case scripts/assurance/regression-evidence/fnd086-new-path.json \
  --case-sha256 ef0bdc7ff764bb849d56deb140811adfafe1e189aca5ec5a6740ec12b1a11843
```

Pinned changed control-state fixture (forces `recompute_complete_domain`, not carry-forward):

```bash
python3 scripts/assurance/verify_incremental_equivalence.py \
  --case scripts/assurance/regression-evidence/fnd086-control-change-recompute.json \
  --case-sha256 7c81dcaea7d0a95055f16c83c9386e165fdfe25738cd96c963c316cbdfbe1134
```

PR smoke also runs `scripts/tests/test_fnd086_control_change_shadow_smoke.py`, which derives the digest at runtime.

The first run warms the incremental input from the before snapshot. A changed complete domain is recomputed conservatively, and an identical complete domain can reuse its result. A full observation is independently executed from the after snapshot and shares neither the old result nor a cached walk. Both encoded receipts bind the same target evidence, policy, configuration and engine version through the existing [FND-078 paired evaluator](FND078_PAIRED_ENGINE_EVALUATION.md). A separate bounded transitive closure checks both observations. Pair agreement alone never establishes truth.

Use `--prepare` to inspect the exact synthetic fixture, pair plan, and target-domain pins for receipt replay. To check independently supplied synthetic observations, pass `--observations` containing exactly `baseline` and `candidate` FND-078 receipts and an externally trusted `--observations-sha256`. Case and observation digests use the shared canonical JSON representation, not the pretty-printed bytes. Replay verifies bindings and provenance, not who ran an adapter.

| Shadow status | Meaning |
| --- | --- |
| `shadow_pass` | Full and incremental observations match the independent reference for every registered query. |
| `block_mismatch` | At least one result, completeness claim, or finding provenance contradicts the reference or pinned scope. |
| `block_insufficient` | No confirmed mismatch, but at least one query has incomplete coverage or lacks an independently provable outcome. |

The command returns 1 for either blocking result, 2 for invalid inputs, and 0 for a fixture pass. Every report sets `rolloutAuthorized: false`. Review the recorded dependency changes, fallback decisions, and exact fixture/comparison pins before considering a wider rollout. Run the same checks against approved product adapters and a pinned release cohort before any deployment decision. These fixture and coordinator tests do not validate the production equivalence of neighborhood reuse for changed inventories.

## Product reachability shadow tests

The focused Release lane also runs the production SecureNow inventory comparer, diff consumer, neighborhood runner and intended-reachability engine on a fixed synthetic inventory. Before the added relationship, the inventory contains a public-IP start and an adjacent interface but neither storage account is reachable. The new interface-to-storage relationship must produce exactly the expected two observed hops to the first account. A fresh full engine uses the same target capture and an independent empty path store. Both walks must emit the same expected path and one finding, with no search-limit rows. The second storage account is a disconnected control.

A separate case derives an empty output witness from an actual reachability run. The versioned dependency check accepts that witness for complete unchanged evidence, rejects the changed relationship, and rejects an incomplete target even with the same content hash and an empty diff. It must not issue a reusable receipt for the incomplete target.

```bash
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~SecureNowArchitectProductReachabilityShadowTests'
```

This probe uses in-memory I/O doubles and substitutes neutral results for the unrelated privilege and toxic-combination engines. It exercises the neighborhood entry point and the versioned reuse guard separately, not the full hosted scheduler, SQL repositories, other path families, or a release cohort. It does not enable neighborhood mode or authorize rollout.

When `EnableDependencyAwareAnalysisReuse` is on, `Versioned_added_relationship_uses_neighborhood_recompute_and_matches_full_oracle` additionally drives the versioned post-materialize coordinator with a bounded changed journal delivery, admits `neighborhood_recompute`, runs the production neighborhood runner on the same synthetic inventory, and requires bit-for-bit hop agreement with an independent full reachability oracle. That case is still a fixed cohort fixture, not representative release-cohort proof.

`Versioned_coalesced_relationship_additions_use_neighborhood_recompute_and_match_full_oracle` mirrors the coalesced inventory shadow with a single diff and journal page carrying two local `RelationshipAdded` receipts (each with a bridge cloud resource id). The versioned coordinator must still admit `neighborhood_recompute` and match the full oracle hops.

Relationship **removal** and other wide receipt classes stay on **`full_recompute`** in the versioned coordinator; the removal cohort is covered by `Versioned_removal_shadow_compares_only_read_only_exact_receipts`. A changed journal delivery whose `RelationshipAdded` receipt omits `CloudResourceId` sets **`WholeScopeRequired`** (`Relationship_added_without_cloud_resource_id_requires_whole_scope` in `SecureNowReassessmentJournalWindowTests`).

## G-OPS-18 pilot checklist ↔ FND-116 authority conflict oracle

Isolated incremental reuse pilot rehearsal (**G-OPS-18**, **FND-086** **1d–1e**) and mounted export honesty share the same authority-conflict vocabulary: sealed historical replay must not treat inventory carry-forward as adjudication, and deliverables stay blocked while `unresolved_evidence_conflict` remains. Before claiming pilot closure, run the pinned JSON oracle harness and read the SQL pairing map:

- Oracle cases: `tests/assurance/fnd116/conflict-gate-cases.json`
- Pairing doc: `tests/assurance/fnd116/SQL_PAIRING.md`
- Scoped agent verification: `FullyQualifiedName~Fnd116CrossProductConflictGateHarnessTests|FullyQualifiedName~Fnd116MountedExportConflictGateTests`

### G-OPS-18 pilot evidence attachment (owner)

When closing **FND-086 1d–1e** or filing **G-OPS-18**, attach:

1. Worker equivalence workflow run URL + commit SHA ([pr-securenow-restart-rehearsal](../../.github/workflows/pr-securenow-restart-rehearsal.yml)).
2. FND-116 oracle command output (harness + mounted export tests above).
3. `tests/assurance/fnd116/SQL_PAIRING.md` row citations for any SQL integration runs executed on disposable staging.
4. Explicit statement that `EnableDependencyAwareAnalysisReuse` was enabled only in the isolated pilot scope.

### Agent-printable template (no credentials)

```bash
python3 scripts/assurance/print_fnd086_gops18_pilot_evidence_template.py \
  --pilot-scope "<isolated scope>" \
  --workflow-run-url "<pr-securenow-restart-rehearsal run URL>" \
  --commit-sha "<full git sha>"
```

Guarded by `scripts/tests/test_fnd086_assurance_doc_smoke.py` and `test_fnd086_gops18_pilot_evidence_template.py` in optional agent slices.

### Copy-paste evidence block (owner)

```text
G-OPS-18 / FND-086 1d pilot evidence
- Pilot scope (subscription / feature flag): <describe isolated scope>
- EnableDependencyAwareAnalysisReuse: true only in that scope (yes/no + where)
- Worker rehearsal workflow run: <pr-securenow-restart-rehearsal URL>
- Commit SHA: <full git sha>
- FND-116 harness: dotnet test ... Fnd116CrossProductConflictGateHarnessTests|Fnd116MountedExportConflictGateTests (attach TRX or log excerpt)
- SQL pairing (if run): tests/assurance/fnd116/SQL_PAIRING.md rows + pr-focused-api-sql run URL
- Rollout authorized: false (shadow/fixture only until owner signs separate decision)
```

## Real Worker and disposable SQL rehearsal

The [focused restart workflow](../../.github/workflows/pr-securenow-restart-rehearsal.yml) also selects the named FND-086 equivalence case. It builds the actual Worker and API test from one pinned PR revision, uses the existing synthetic extractor upload and fresh loopback SQL catalog, and admits each job separately. Graph enforcement stays off. The fixture has one synthetic storage resource and uses the recorded public-network setting to define the independently expected one-hop intended path. That path is an architecture observation, not proof of working network access.

The case compares a changed capture that requests reuse with a fresh, explicitly full admission over an independently uploaded equivalent capture. It checks exact hop order and observed provenance, no search-limit records, and no copied receipt lineage. Turning the setting off must recompute and match the independently run private control's empty result. Adding a synthetic Reader assignment must also recompute without inventing a network path. Finally, an otherwise identical, unadmitted capture with a known completeness gap must record a failed job with `incomplete_or_stale_inventory`, no successful receipt or reuse checkpoint, and no path rows. The earlier successful path result must remain intact.

This is a hosted test of the conservative versioned fallback, not proof of neighborhood reuse for changed inventories, every identity or network rule, or a representative release cohort. Record the actual hosted outcome before treating any of the cases as executed evidence.

## FND-125 coalesced changes and missing lineage

The product shadow suite also starts from an inventory with no reachable asset and independently tests each of two relationship changes. Neither change produces a path alone. The two changes together connect the previously isolated start to the previously unreachable asset. The actual IE-06 comparer and neighborhood runner use the combined target, and a separate full reachability engine and empty output store independently evaluate that same capture. Both must return the hand-specified hop sequence and one finding with observed provenance. There is no cached baseline path to select for invalidation.

The same suite checks the existing versioned guard on two complete captures with matching content when the prior scoped receipt is missing. It must return `source_lineage_missing`, issue no reusable receipt and not read old path outputs. A fresh full run still derives the expected target path. The existing incomplete-capture test remains separate. These are focused synthetic regressions for existing components, not a new event-triggered product integration, a deployment claim, or a proof of broad equivalence for all path families. Live change-journal coalescing, richer provenance and hosted fallback verification remain separate from this test.
