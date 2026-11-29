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

The path-scoped check runs the reviewed fixtures and separate full and incremental **test-only** producers under both product labels, plus the legacy .NET check. These are not execution receipts from ArchLucid or SecureNow. The reviewed master did not expose an end-to-end conditional acceptance receipt producer for FND-136 through FND-139. Production coverage, migration and delivery remain unverified until those product pipelines produce independent receipts.
