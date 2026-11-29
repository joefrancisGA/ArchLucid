# FND-123 operational impact assurance

This offline, test-only increment uses the [synthetic-world independence convention](../library/SECURENOW_SYNTHETIC_AZURE_WORLDS.md) and reuses the [FND-078 canonical JSON and pin verification](FND078_PAIRED_ENGINE_EVALUATION.md) convention. It does not collect provider data, execute remediation, mutate customer environments, or authorize release.

## Independent expectations

The [checked-in worlds](../../tests/assurance/fnd123/operational-worlds.json) contain hand-written expected service states, critical-outage bounds, and safety outcomes. An independent bounded reference checker enumerates every combination of unresolved availability inputs. All consumers of a shared provider use the **same** availability assignment. Each service needs all its dependency groups, and each group needs at least one surviving alternative. Directly removed resources are down. Cycles and references to undeclared nodes are unsupported by this bounded reference, not considered safe. Represent incomplete topology explicitly with an unknown dependency.

| Case | Expected outcome |
| --- | --- |
| Billing worker loss | Billing is out, with one critical outage. |
| Order cascade | The ledger and checkout fail, but the independent support path remains up. |
| Independent secondary | Losing the primary does not interrupt orders. |
| Unobserved secondary | Orders may or may not remain up. The outage bound is zero to one. |
| Rollback unavailable | The change is unsafe even without modeled downtime. |
| Protected service | Losing payments violates a hard constraint despite staying within the numeric outage budget. |
| Shared unknown provider | Two services may fail together. Unknown approval also prevents a safe assessment. |

A failed prerequisite or hard constraint is unsafe in the applicable world. Missing prerequisites or mixed outcomes across feasible worlds remain unknown. This is not a general-purpose graph or risk engine.

## Compare and hold

Use the exact reviewed suite and a **separately produced** candidate prediction bundle. Do not create candidate outputs by copying expectations or by running the oracle. The tests do this only for positive and mutated negative controls of the checker, not to establish product correctness.

- The prediction has `schemaVersion: 1`, `scope`, `suiteSha256`, `releaseSha`, `capturedUtc` and `cases`. Each result has `caseId` and `impact` with `services`, `criticalOutages` (lower and upper bound), and `safety`. Predictions must match the complete service set for each case.
- Digests are SHA-256 over FND-078 canonical JSON. Inputs and their expected digests should come from reviewed release evidence custody. A digest binds bytes, not author identity or collection authorization.
- Any difference in a fixture's three assurance outputs blocks. Missing cases give an insufficient result, never a pass. An independently observed outage on a critical or protected service that a safe prediction said was available also places a hold. Do not interpret a hold as proof the change caused the outage.

```sh
python scripts/assurance/evaluate_operational_impact.py \
  --suite tests/assurance/fnd123/operational-worlds.json --suite-sha256 "$REVIEWED_SUITE_PIN" \
  --prediction candidate-impact.json --prediction-sha256 "$CANDIDATE_PREDICTION_PIN" \
  --release-sha "$CANDIDATE_SHA"
```

Exit codes are 0 for this offline check passing, 1 for blocked or insufficient, and 2 for invalid or unreadable input. A report always says `promotionAuthorized: false`. A release caller should hold on anything other than an exact, pinned pass. The focused PR workflow checks the fixture and fail-closed behavior independently of the product.

## Compare authorized observations when available

Pass both `--observations` and `--observations-sha256` for the reviewed, scoped bundle. It contains `schemaVersion: 1`, `scope`, `predictionSha256`, `windows` (ordered non-overlapping `baseline` and `current` UTC ranges), and `records`. Each record identifies `caseId`, `service`, `changeId`, `evidenceSha256`, `observedUtc`, and `state`. Observations must be subsequent to the bound prediction timestamp and within one of the declared windows. A change-and-service pair and evidence digest cannot be counted twice. Use the same scope, evidence collection criteria and comparable case mix in both windows.

The report preserves predicted versus observed state, evidence pins, known and unknown outcome counts, and the difference in mismatch rates in basis points. An undefined rate or drift is null, not zero. Changes in sample mix can change the rates. Neither an agreement nor a mismatch establishes causation or certifies safety. No independently authorized post-change data is bundled. Tests exercise synthetic observation records.

## Remaining product integration

A check of the FND-117–122 runtime output requires a product adapter that independently captures predictions for these worlds. The current master scan did not find that adapter or an authoritative release caller for this evidence. This PR does not wire one to deployment, change any mandatory release policy, or mark FND-123 complete. Before enabling promotion enforcement, validate the real adapter with these cases and the false-safe controls, and have release owners wire the exact candidate report and observed-evidence custody into the existing promotion flow.
