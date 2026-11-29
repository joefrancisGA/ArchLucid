# FND-145 systemic cause and durable remediation assurance

This is an offline test suite. It does not apply Terraform, deploy an artifact, probe a customer system, or authorize promotion. The fixture contains normalized Terraform module addresses and versions and synthetic Azure instance views. It tests attribution and verification over those inputs, not provider collection or Terraform parser correctness.

## Independent expected results

| World | Reviewed outcomes |
| --- | --- |
| Shared module and partial rollout | Alpha and beta inherit the defect. A third instance has a safe override. Two findings on alpha still describe one exposure. The supported shared fix covers exactly alpha and beta for ten synthetic points. A bulk action that breaks the protected override and a disruptive shortcut both lose despite a favorable tie-break order. |
| Nested modules and questionable provenance | The inner and outer module causes are separate. A wrong module address, missing lineage and foreign scope do not support attribution. Only the proven inner fix and bounded outer instance fix are selected. |
| Runtime-only drift | An effective configured control but exposed runtime establishes drift, not a defect in the common module. Select a resource-level correction instead of a source change. |

The shared-module timeline separately checks source correction, an approved version, a corrected deployment, and matching-generation runtime effectiveness. Alpha becomes effective before beta. Evidence from beta's previous generation does not close it. Alpha then returns to the old version and is recorded as regressed. A later safe deployment alone is not prevention. A valid rejection of the known old version tied to the corrected current generation and checkpoint is required. A receipt tied to the previous generation is rejected. Beta never receives recurrence-prevention credit merely because its runtime became effective.

Each timeline states expected baseline attribution, exact covered instances, deduplicated score, and per-instance milestones. The Python oracle enumerates feasible portfolios independently and verifies the handwritten expectations. The native C# cases give the **existing portfolio optimizer** the reviewed, normalized inputs. The Python suite verifies that those inputs are a reproducible projection of the pinned corpus. The optimizer receives one canonical scenario per affected instance and separate eligible-action, cost and disruption inputs, not the expected plan. The native tests also force the unsupported bulk action and excessive-disruption action and require no feasible recommendation. This does not validate the production causal graph builder or an end-to-end rollout pipeline.

## Compare scoped receipts

The canonical FND-078 SHA-256 pin for [the reviewed corpus](../../tests/assurance/fnd145/systemic-worlds.json) is `5f5bdf50f2ccb5af72b5a6b2dedd807c1e9ffc1a0b073e342efcb8e9e854d9fc`. Generate a request for each product. The request supplies the synthetic source, observations, action proposals and constraints without the expected results.

```sh
harness=scripts/assurance/evaluate_systemic_remediation.py
cases=tests/assurance/fnd145/systemic-worlds.json
for product in ArchLucid SecureNow; do
  python "$harness" --suite "$cases" --suite-sha256 "$REVIEWED_PIN" \
    --release-sha "$CANDIDATE_SHA" request --product "$product" > "$product-request.json"
done
python "$harness" --suite "$cases" --suite-sha256 "$REVIEWED_PIN" \
  --release-sha "$CANDIDATE_SHA" compare \
  --receipt ArchLucid-receipt.json "$ARCHLUCID_PIN" \
  --receipt SecureNow-receipt.json "$SECURENOW_PIN"
```

The receipt echoes `schemaVersion`, `scope`, `suiteSha256`, `releaseSha` and `product`. Each receipt world includes `worldId`, `attribution` by instance, a `plan` with `selected`, `coveredInstances`, and `benefit`, and the full list of `checkpoints`. Every checkpoint includes `at` and per-instance `state` and ordered `milestones`. Pins identify content, not the observed source or authority.

The comparison reports correctly attributed instances versus independently attributable instances, missed systemic instance attributions and causes, false attributions, premature closures and unsupported prevention claims, and instances with matched or missed recurrence-prevention evidence. Counts are limited to these worlds, and repeated checkpoint claims are not distinct incidents. Failure or missing evidence holds promotion review. Exit codes are 0 for an advisory match, 1 for a mismatch or incomplete evidence, and 2 for malformed or unpinned input.

The focused workflow runs the reviewed oracle, input-only test receipts, negative controls, and native optimizer cases. Product release evidence still needs receipts from actual FND-141 through FND-144 integrations in both products. The test-only receipt producer is not a product source, and native optimizer agreement does not prove causal attribution or live deployment behavior.
