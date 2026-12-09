# FND-140 conditional risk acceptance regression assurance

This offline suite tests whether an existing waiver still covers a finding as facts change. It deliberately separates recorded approval history, current waiver coverage, factual severity, and a review notice intent. The test does not send notices, mutate a customer environment, change runtime policy, revoke an approval or authorize release.

## Reviewed case matrix

| Timeline | Independently specified result |
| --- | --- |
| Compensating control lost | Coverage ends without reducing the original severity. Review opens once even when a later recomputation confirms the same loss. |
| Wider attack surface | A newly in-scope path invalidates the old approval for the affected finding even though its identity, severity, and numeric risk do not change. |
| Cumulative deterioration | Individually small changes are compared with the approved baseline. A review opens only when the accumulated increase reaches the material threshold. Fixture scores are synthetic cardinal values, not production thresholds. |
| Equivalent recomputation | Changed revision and reordered evidence leave the material inputs identical. Neither an extra review nor unnecessary incremental predicate evaluation is expected. |
| Missing and contradictory evidence | Either condition lifts suppression without claiming a confirmed breach. Later evidence confirms the breach without duplicating an already open review. |
| Expiry without an event | The affected approval stops granting coverage at the fixture deadline despite zero fact deltas. The unrelated valid approval is unchanged. This test does not prescribe production reminder boundaries or create an automatic renewal or notice. |
| Legacy migration and authority | A legacy record supplies no new conditional coverage. Unapproved and foreign tenant, workspace or project records do not suppress a finding or open a notice. The original scope and approval digest remain unchanged. The out-of-scope identifiers are synthetic test labels and do not imply exposing foreign approvals in a product response. |

Every world verifies that the original approval digest and observed severity are preserved and that an unrelated valid waiver still covers its own finding. Negative-control receipts retain suppression after a breach, rewrite approval history, lower a finding's severity, widen scope, miss quiet expiry, omit or delay a review, and report duplicate notices. Conditional coverage, reviews, and notice intents must all match independently written expectations.

The scoped .NET check compiles the existing legacy record, exact scope guard, expiry reminder window, and reminder-key primitives from their actual source files. It verifies deserialization without inventing evidence, all three scope boundaries, read-only preservation of history, reminder boundary handling and stable keys across duplicate observations. It does not verify database migration, stored-history immutability, customer delivery or a product-conditional lifecycle. In particular the existing reminder window includes the deadline while the synthetic conditional waiver stops covering at that deadline. Those are different decisions.

## Receipt comparison and promotion evidence

The [reviewed worlds](../../tests/assurance/fnd140/waiver-worlds.json) specify a complete independent snapshot and explicit decisions at each synthetic checkpoint. The full-state oracle evaluates those snapshots without the candidate cache. Requests strip the expected results. Incremental requests keep every clock checkpoint but send only changed observations. Both producers must consider clock eligibility and must not treat a no-event checkpoint as proof that a waiver is still valid.

The canonical FND-078 SHA-256 pin for these worlds is `53aadf7f9c74d3e514b59fcf31f06d3d21b758e14379cb0c05cc62332c769931`. Generate a request for each product and mode:

```sh
harness=scripts/assurance/evaluate_conditional_risk_acceptance.py
suite=tests/assurance/fnd140/waiver-worlds.json
for product in ArchLucid SecureNow; do
  for mode in full incremental; do
    python "$harness" --suite "$suite" --suite-sha256 "$REVIEWED_SUITE_PIN" \
      --release-sha "$CANDIDATE_SHA" request --product "$product" --mode "$mode" > "$product-$mode-request.json"
  done
done
python "$harness" --suite "$suite" --suite-sha256 "$REVIEWED_SUITE_PIN" \
  --release-sha "$CANDIDATE_SHA" compare \
  --receipt ArchLucid-full-receipt.json "$AL_FULL_PIN" \
  --receipt ArchLucid-incremental-receipt.json "$AL_INCREMENTAL_PIN" \
  --receipt SecureNow-full-receipt.json "$SN_FULL_PIN" \
  --receipt SecureNow-incremental-receipt.json "$SN_INCREMENTAL_PIN"
```

Each receipt echoes `schemaVersion`, `scope`, `suiteSha256`, `releaseSha`, `product`, and `mode`. It replaces the request worlds with `worldId` and checkpoint rows. At each `at` tick, `decisions` maps waiver IDs to `state`, `suppressed`, observed `severity`, and `approvalSha256` of the original approval, including its scope and rationale. `reviews` contains waivers with an open reconsideration. `notices` records the review intents actually emitted that tick. Notice IDs are waiver IDs within that world and tick. Duplicates are reported and block even if a recipient would later deduplicate them. Inputs and receipts use canonical FND-078 JSON. Digests bind bytes and do not authenticate the receipt producer.

Reports include per-world detection delay in synthetic ticks, missed review and material triggers, unnecessary notices, unnecessary open-review checkpoints, and invalid suppression counts per waiver per checkpoint. A late matching notice is measured as delayed rather than simultaneously missed and unnecessary, but the outcome still blocks. A material mismatch blocks, an absent product/mode is insufficient, and malformed or unpinned evidence is invalid. Exit codes are 0 for an advisory match, 1 for blocked or insufficient, and 2 for invalid. Require focused regression evidence from actual candidate pipelines before promotion. The comparison never authorizes promotion itself.

The path-scoped check runs the reviewed fixtures and separate full and incremental **test-only** producers under both product labels, plus the legacy .NET check.

### Product receipt producer (engineering slice)

`scripts/assurance/fnd140-conditional-receipt/` emits receipts by driving the shipped **FND-138** (`ConditionalRiskAcceptanceConditionValidity`) and **FND-139** (`ConditionalRiskAcceptanceReconsiderationPreview`) boundaries. CI proves all **four** receipts match the independent waiver-worlds oracle (`scripts/ci/tests/test_fnd140_product_receipt.py`).

```sh
export PATH="$HOME/.dotnet:$PATH"
REVISION="$(git rev-parse HEAD)"
bash scripts/assurance/generate_fnd140_product_receipts.sh
# Compare with pinned baselines via evaluate_conditional_risk_acceptance.py compare (see above).
```

Incremental receipts route checkpoint deltas through **FND-137** `ConditionalRiskAcceptanceRevalidationSelector` (synthetic bindings derived from each world) before **FND-138/139** evaluation.

Committed evidence (receipt digests + oracle `compare` report) lives under `docs/assurance/evidence/fnd140/<releaseSha>/`; authoritative folder name is in `LATEST`. Refresh with:

```sh
python3 scripts/assurance/record_fnd140_evidence.py
```

Owner staging promotion steps: `FND140_STAGING_RECEIPT_CHECKLIST.md`. **Honesty:** Product receipts still exercise offline FND-138/139 boundaries. Disposable SQL evidence for **FND-136 writer → FND-137 index** is documented in `docs/assurance/FND140_SQL_PIPELINE_SLICE.md` (`SqlFnd140WriterIndexHandoffTests`). Live **disposition suppression routing** (inspect enricher, disposition guard, pre-commit/pre-finalize counts) is engineering-delivered; authorized customer notice **delivery** is not claimed (**G-ASSURANCE-31**). SecureNow receipts route through `SecureNowFnd140ReceiptBoundary` (shared evaluators; `test_fnd140_securenow_parity.py` pins byte parity with ArchLucid except the `product` label). Production promotion and staging receipts remain unverified until owner-authorized execution per **G-ASSURANCE-46**.

## First product verification slice

Start with three worlds from the unchanged, pinned suite. These are the first cases to inspect, not a reduced suite or an alternate oracle. Use the existing request and receipt commands above with all seven worlds. A three-world partial receipt is not sufficient promotion evidence.

| World | Required decision in both full and incremental modes | Review and notice intent |
| --- | --- | --- |
| `control-loss` | Covered at tick 0. At ticks 2 and 3 the primary is `review-required` and no longer suppressed. The changed source revision at tick 3 does not restore coverage. | One review starts and one intent is captured at tick 2. The same review stays open at tick 3 with no duplicate intent. |
| `expanded-surface` | Covered at tick 0. The new path at tick 4 makes the primary `review-required` and unsuppressed even though the finding identity, severity and numeric risk are unchanged. | One review and one captured intent at tick 4. Failure to revalidate because the finding itself is unchanged blocks the result. |
| `quiet-expiry` | Covered at ticks 0 and 4. The primary is `expired` and unsuppressed at ticks 5 and 6. At tick 5 the incremental request has an empty change set. | No reconsideration or notice intent in this fixture. Evaluate the explicit clock checkpoint even without any fact event. |

Across these cases the unaffected approval stays covered, the affected finding stays high severity, and both original approval digests remain unchanged. Compare at every checkpoint rather than just final state. An intent is a value captured in the test boundary, never a message sent.

1. **Bind inputs and authorization.** Pin the existing suite and the exact candidate commit. Use only approved isolated test scopes and a controllable clock. Map the synthetic project, findings and approvers through the existing exact-scope approval and evidence boundary. If a required product reader or producer is absent, record it as missing. Do not fill evidence from fixture answers or repurpose a live project, policy setting, or notification destination.
2. **Use actual product entry points.** For each product, route the input-only full request through whole-scope evaluation with fresh state at each tick. Route its incremental request through the normal checkpoint and dependency revalidation path, including every clock tick. Drive both with the same pinned initial approvals and observations. Do not share incremental cache state with the full run. Capture decision state, suppression, severity, the original approval digest, open reviews and intent records through an isolated read-only observer or test sink. Do not alter existing waivers or enable live delivery.
3. **Record the comparison.** Keep the four full/incremental receipts, each canonical digest, actual evaluated revision, test-scope identity, producer entry point and job/log link. Verify producer provenance separately because the digest covers bytes only. Run the existing comparator. Require all four complete receipts, exact checkpoint decisions and no missed material triggers, invalid suppression, late reviews or duplicate intents. Keep the approved control's coverage and original approval history unchanged. A passing report remains advisory.
4. **Gate on real dependencies.** The exact-head [FND-136 SQL history run](https://github.com/joefrancisGA/ArchLucid/actions/runs/47374863313) must prove the two named legacy/history cases pass without skips before the trusted approval publisher begins. FND-137 then supplies read-only change and clock revalidation. Real product evidence for materiality and notice-intent behavior depends on the corresponding FND-138 and FND-139 paths. Do not label a synthetic producer, a SQL storage-only check or a partial adapter as product evidence.

**Preflight (2026-12-04).** At source revision `19bf12beac66ab56dba1266f00966378aef565d2`, all 14 focused offline tests passed. The existing CLI generated all four seven-world input-only requests. The deadline and empty incremental change set were preserved. No product evaluator ran and no product receipt was produced.
