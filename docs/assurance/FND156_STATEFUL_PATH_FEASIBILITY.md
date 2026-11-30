# FND-156 stateful path feasibility regression assurance

This is a finite, offline conformance suite using only symbolic roles, locations, time and permits. It does not accept cloud inventories, evaluate real authorization policies, connect to targets, exercise customer environments, or change production code.

## Independent cases

| Family | Independently specified result |
| --- | --- |
| Incompatible identities | Both individual steps carry confirmed structural confidence but the chain cannot meet the second step's identity requirement. Critical severity does not override this result. |
| Verified handoff | The same chain succeeds when the identity change is evidenced. An existing permit stays with its original role and cannot be used by the new role. |
| Conditional or denied | An unchecked prerequisite or missing evidence is unknown. A known failed prerequisite or explicit denial cannot be substituted for authorization. |
| Revisit and state collision | A location must be revisited with a known permit. A separate case reaches the same location at the same tick through two paths, but only one arrival carries the necessary permit. Merging by location and time loses a valid result. |
| Temporal window and expiry | Half-open validity windows cannot be joined across incompatible times. A permit expiring at the use tick is not valid, while a fresh permit supports the same chain. |
| Alternate path | A denied route must not stop the bounded evaluator before it finds a supported alternative. |
| Bounded search | Zero or insufficient expansion budget is incomplete, not infeasible. A sufficient budget recovers the reviewed witness. |
| Incremental invalidation | Reordering identical evidence permits reuse. Revocation, removal, restoration, and a new evidence revision require reevaluation. |
| Scope and coverage | Foreign-scope evidence cannot authorize the symbolic step. Even a locally reproducible witness cannot establish the gated result from a declared incomplete input. |

Exactly one tick elapses per symbolic step. The fixture's query horizon is a reviewed finite domain and differs from the candidate's expansion budget. The oracle enumerates traces within that domain without pruning. The separate test-only queue traversal deduplicates on location, principal, tick, permit and evidence certainty and consumes a patch rather than a full input in incremental mode. Reuse is conservative. Semantic changes invalidate that frame's result, without claiming partial recomputation or production performance.

Each feasible receipt must carry a known-evidence sequence of states. The comparator independently replays the states and accepts another verified witness within scope, even if it differs from the handwritten witness. Unknown, incomplete and infeasible cases must withhold authority. A scoped `model-supported` result is not evidence of an observed incident, broad absence, authorization to act, or release approval.

The native comparison compiles the existing .NET structural guard and projects the incompatible and compatible fixtures into its current hop contract. It demonstrates that the guard assigns the same confirmed structural confidence to both pairs. The guard does not consume predecessor identity or permit state, so neither result alone establishes whole-path feasibility. This is a boundary check, not a claim that the product's stateful pipeline ran.

## Native report boundary

The focused check also compiles the existing `SecurityEvidencePathReportAssembler`, the projection called by `SecurityEvidencePathReportQueryService`. Its inputs are synthetic records at the projection boundary. The eight cases verify that a path, depth, or fan-out cap and missing identity evidence remain visible as unevaluated even when the ranked list is empty. They also check a ranked path alongside a cap, a rank from the wrong snapshot, insufficient evidence despite a rank, and an empty projection without verified coverage.

Run both native checks with the reviewed fixture. The output path is optional.

```sh
dotnet run -c Release --project scripts/assurance/fnd156-structural-guard/StructuralGuardAssurance.csproj \
  -- tests/assurance/fnd156/symbolic-worlds.json "$OUT_DIR/fnd156-native-boundaries.json"
```

The focused CI check uploads `fnd156-native-boundaries.json` for inspection. That artifact describes the structural and reporting checks. It is not a product or mode receipt and is rejected by the comparison below. The assembler does not verify the path, validate scope at the repository boundary, or compute a completion receipt. It does not expose the versioned principal and capability trace or the full and incremental execution needed from FND-151–155. This check therefore leaves all four product/mode receipt slots unverified and cannot support promotion.

## Pinned comparison

The [reviewed fixture](../../tests/assurance/fnd156/symbolic-worlds.json) pin is `902e2bab25b5d534c9e1defd8169337af9a879dec2253d37d0684c6cd6f6da51`. Use canonical FND-078 JSON for all pins. Requests omit the handwritten outputs. Generate one for each product and mode:

```sh
runner=scripts/assurance/evaluate_stateful_path_feasibility.py
cases=tests/assurance/fnd156/symbolic-worlds.json
for product in ArchLucid SecureNow; do
  for mode in full incremental; do
    python "$runner" --suite "$cases" --suite-sha256 "$REVIEWED_PIN" \
      --release-sha "$CANDIDATE_SHA" request --product "$product" --mode "$mode" > "$product-$mode-request.json"
  done
done
python "$runner" --suite "$cases" --suite-sha256 "$REVIEWED_PIN" --release-sha "$CANDIDATE_SHA" compare \
  --receipt ArchLucid-full.json "$AL_FULL_PIN" --receipt ArchLucid-incremental.json "$AL_INCREMENTAL_PIN" \
  --receipt SecureNow-full.json "$SN_FULL_PIN" --receipt SecureNow-incremental.json "$SN_INCREMENTAL_PIN"
```

Receipts echo `schemaVersion`, `scope`, `suiteSha256`, `releaseSha`, `product` and `mode`. For each `worldId`, return the ordered `frames` with `id`, `status`, `reason`, `gate`, `witness`, `expandedStates` and `reused`. A witness state contains `via`, `node`, `principal`, `tick` and `permitUntil`, and begins at the authorized initial state with a null `via`. Expanded-state counts and reuse are producer-reported and checked against bounded inputs. Reference transitions examined are measured by the independent oracle and are a different unit. Pins bind bytes, not producer identity or execution.

Reports count false feasible/infeasible classifications, unknown and incomplete results, invalid witnesses, unsupported authority and search work within the fixture. Differences block, missing receipts are insufficient, and malformed or unpinned input is invalid. Exit codes are 0 for an advisory match, 1 for blocked or insufficient, and 2 for invalid. Require independently sourced FND-151–155 pipeline receipts and focused regression evidence before promotion. This suite is not live end-to-end verification and never authorizes promotion.
