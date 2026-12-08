> **Scope:** Advisory engineering assurance for independent cumulative posture and event-replay evidence; not customer data collection, production mutation, or promotion authorization. Engineering row closed **2026-12-07** per [FND127_128_129 engineering closeout](FND127_128_129_ENGINEERING_CLOSEOUT.md); release-custody receipts → **G-ASSURANCE-41**.

# FND-129 cumulative posture and event-replay assurance

This offline, advisory suite follows the [synthetic-world independence convention](../library/SECURENOW_SYNTHETIC_AZURE_WORLDS.md) and reuses the [FND-078 JSON, hash and bounded local process infrastructure](FND078_PAIRED_ENGINE_EVALUATION.md). It does not collect customer data, contact a production service, send notices or authorize promotion.

## Fixture coverage

The [six checked-in worlds](../../tests/assurance/fnd129/posture-worlds.json) contain manually specified expected outcomes. An independent full-state oracle evaluates each recorded inventory instead of replaying deliveries. A scope-specific exposure is counted once even when several paths support it. The fixture scores are synthetic cardinal units, not ordinal risk-severity sums and not product thresholds.

| World | Independent assertion |
| --- | --- |
| Six-month deterioration | Individually small changes reach 9 points on day 120 and 11 on day 150. The first alert is day 150. A second qualifying path to the same exposure does not add weight. |
| Disrupted delivery | A missing route event is recovered from inventory and activates a previously absent path. Duplicate and stale late events do not create another alert or resurrect the recovered exposure. A subsequent delivery gap is reconciled. |
| Benign fluctuation | Fluctuation above the accepted baseline does not cross the configured delta. |
| Score version | A mismatched score version is incomparable, not observed deterioration. A compatible capture can still trigger the alert. |
| Coverage loss | The score and criticality become unknown. The episode remains open until comparable evidence confirms recovery. |
| Critical bypass | Critical exposure opens below the ordinary threshold and escalates an existing material episode immediately, without duplicate notices. |

## Candidate evidence contract

Generate an input-only request for each product. It contains a fixture digest, exact candidate revision, synthetic scope, policy, dependency predicates and chronological checkpoints. Checkpoints contain observed score version, coverage, event deliveries and a reconciliation snapshot **only** where a trusted inventory reconciliation occurs. A reconciliation contains `present` and `throughSequence`, the effective stream watermark for that checkpoint. Do not reuse the oracle or read hand-written expectations to produce candidate outputs.

```sh
harness=scripts/assurance/evaluate_cumulative_posture_replay.py
suite=tests/assurance/fnd129/posture-worlds.json
python "$harness" --suite "$suite" --suite-sha256 "$REVIEWED_SUITE_PIN" \
  --release-sha "$CANDIDATE_SHA" request --product ArchLucid > archlucid-request.json
python "$harness" --suite "$suite" --suite-sha256 "$REVIEWED_SUITE_PIN" \
  --release-sha "$CANDIDATE_SHA" compare \
  --receipt archlucid-receipt.json "$ARCHLUCID_RECEIPT_PIN" \
  --receipt securenow-receipt.json "$SECURENOW_RECEIPT_PIN"
```

A receipt has `schemaVersion: 1`, `scope`, `suiteSha256`, `releaseSha`, `product` and `worlds`. Each world has `worldId`, `checkpoints` and `counters`. A checkpoint records `day`, `state`, `score`, `critical`, `action` and `episodeOpenedDay`. See the fixture expectations for the exact outcome vocabulary. Counters contain `pathChecks` and `elapsedMillis` or are null if not instrumented. Count each actual evaluation of a complete path predicate once. Compare this metric only when both sides use that work unit. Digests for JSON inputs are over FND-078 canonical JSON, not the original formatted bytes.

The optional `run --adapter PRODUCT FILE SHA256` path can launch a reviewed offline adapter for each product. It takes raw artifact hashes and measures complete local execution elapsed time independently. It uses a minimal environment, temporary working directories, a bounded process timeout and a bounded JSON response. This is not an executable sandbox. Use only trusted offline artifacts and independently attest any sidecar dependencies. Hashes bind bytes, not publisher identity or authorization. Use `--receipt-dir` with a new directory to retain exact canonical receipt bytes and rerun comparison under release custody.

## Metrics and promotion behavior

- Detection delay uses synthetic checkpoint days. A late notice of the same type during the expected episode is counted as late, not simultaneously missed and false. Missing checkpoints suppress notice metrics instead of interpreting incomplete evidence as zero alerts.
- Missed notice and episode counts distinguish episode openings from escalation. Unmatched early, spurious and duplicate notices count as false notices.
- Savings use the full reference path-check count minus reported candidate checks, only when all outcomes match. Candidate counts and per-world times are self-reported. Local runner wall time is separately labeled and is not a product benchmark. No CPU, memory, cloud or customer performance claim is made.
- A material divergence or breached reported resource limit is blocked. Missing product, world, checkpoint or measurement is insufficient. Malformed or unpinned inputs are invalid. Exit codes are 0 for an advisory pass, 1 for hold and 2 for invalid evidence. Reports never authorize promotion.

The focused Python workflow checks the fixture and oracle, exercises negative controls, and runs a separate test-only incremental producer against the input-only request. It is not a run of either product. A release caller still needs receipts from both pipelines, scoped evidence and reproducible instrumentation before using this advisory result in a release gate.

## Paired count-only receipts

The [offline count producer](../../scripts/assurance/fnd129-count-receipt/ArchLucidCountReceipt.csproj) supports both products for the disrupted-delivery and six-month gradual-deterioration worlds. Both modes validate and reconcile the same input-only checkpoint stream. ArchLucid measures modeled assets through its production diagram parser, graph compiler and segmentation analysis. SecureNow supplies synthetic intended-path witnesses to the read-only ledger boundary, uses production observation normalization and measures the exact checkpoint through the production trend reader. The comparison covers the two downstream product measurements, not two independent event-ingestion or reconciliation pipelines.

Build in a clean checkout of the reviewed candidate commit. Supply its exact revision and the reviewed suite pin, then generate two separately bound input-only requests. Retain the exact emitted receipts and record each raw file SHA-256 separately before comparison.

```sh
harness=scripts/assurance/evaluate_cumulative_posture_replay.py
suite=tests/assurance/fnd129/posture-worlds.json
project=scripts/assurance/fnd129-count-receipt/ArchLucidCountReceipt.csproj
assembly=scripts/assurance/fnd129-count-receipt/bin/Release/net10.0/ArchLucidCountReceipt.dll
dotnet build "$project" -c Release -p:EngineRevision="$CANDIDATE_SHA"
for product in ArchLucid SecureNow; do
  python "$harness" --suite "$suite" --suite-sha256 "$REVIEWED_SUITE_PIN" \
    --release-sha "$CANDIDATE_SHA" request --product "$product" > "$product-request.json"
  dotnet "$assembly" "$REVIEWED_SUITE_PIN" "$product" \
    < "$product-request.json" > "$product-count-receipt.json"
done

python scripts/assurance/compare_fnd129_count_receipts.py --suite "$suite" \
  --suite-sha256 "$REVIEWED_SUITE_PIN" --release-sha "$CANDIDATE_SHA" \
  --archlucid-receipt ArchLucid-count-receipt.json "$ARCHLUCID_COUNT_RECEIPT_PIN" \
  --securenow-receipt SecureNow-count-receipt.json "$SECURENOW_COUNT_RECEIPT_PIN"
```

The comparator verifies both raw receipt pins, exact product and build revisions, the regenerated canonical requests, the named world and every checkpoint for that world. It reports each count and disagreement. Exit code 0 means all five counts agree, 1 means disagreement, and 2 means invalid evidence, including a missing checkpoint. Run [the offline verifier](../../scripts/assurance/verify_archlucid_fnd129_count.py) with the same assembly, request, suite pin and product to check independently specified counts and negative controls. Agreement alone cannot detect a common error. These receipts do not establish weighted score, confirmed criticality, alert decisions, production SQL or live Azure behavior. Do not submit them to the weighted comparator or use them for promotion.

### Six-month gradual deterioration

Use the same paired requests, but pass `six-month-gradual-deterioration` after the product argument to both producer invocations. Add `--world six-month-gradual-deterioration` to the comparator and the offline verifier, and retain a separate pair of receipts. Omitting the world keeps the original disrupted-delivery behavior.

The seven checkpoints are days 0, 30, 60, 90, 120, 150 and 180. The independent distinct-asset counts are `0, 1, 2, 3, 4, 5, 6`. At day 60 the newly present fact supports a new asset and a second path to the first asset, so the expected count increases by one, not two. ArchLucid routes both paths to one target in the compiled diagram. SecureNow passes both witnesses with the same asset ID to its observation normalizer and reads the distinct count through its trend reader. Negative controls remove each supporting fact in turn, check that an incomplete path cannot add an asset, and reject missing months or a receipt for the wrong world. The weighted score and alert timing are outside this result.

#### Verified six-month merge evidence

On 2026-12-06, the local focused Release harness at [`477b774eae36`](https://github.com/joefrancisGA/ArchLucid/commit/477b774eae367e3e60e76b1866a22dce11e9968a) ([PR #9774](https://github.com/joefrancisGA/ArchLucid/pull/9774)) produced `0, 1, 2, 3, 4, 5, 6` for both products at days 0, 30, 60, 90, 120, 150 and 180. Both measured two distinct assets at day 60, when the second path to the first asset also became available. The suite SHA-256 is `d79dfb6b0eb5ea0296282a18377d93d34f4d0f39833731f0d5a13f0c2793a4a3`.

| Retained artifact | SHA-256 of the exact file bytes |
| --- | --- |
| [ArchLucid six-month count receipt](evidence/fnd129-count/477b774eae367e3e60e76b1866a22dce11e9968a/ArchLucid-receipt.json) | `268e4075cdb3bc9dea19011fa87108b3d5de87552d865f73d08585d46889c40e` |
| [SecureNow six-month count receipt](evidence/fnd129-count/477b774eae367e3e60e76b1866a22dce11e9968a/SecureNow-receipt.json) | `cf72686e28e8f185c16cea1708bc6d055b8750bf16de031cae19625930071680` |
| [Six-month count comparison](evidence/fnd129-count/477b774eae367e3e60e76b1866a22dce11e9968a/comparison.json) | `13c90b3663143dc4c84957308cd4349562482e3187cd3d022bbe767ba66743d1` |

Each product passed five positive checks and nine rejection checks for this fixture. The comparison was reproduced from the retained receipt bytes. This is offline modeled-asset count agreement, not hosted SQL evidence, weighted posture, alert timing, or promotion authorization.

### Verified merge evidence

On 2026-12-06, a local source-linked Release run at [`d5c0cc88351b`](https://github.com/joefrancisGA/ArchLucid/commit/d5c0cc88351b4171f164076adcb526900fe992a1) ([PR #9759](https://github.com/joefrancisGA/ArchLucid/pull/9759)) produced `0, 0, 1, 0, 0` for both products on days 0–4. The comparator matched all five days. The suite SHA-256 is `d79dfb6b0eb5ea0296282a18377d93d34f4d0f39833731f0d5a13f0c2793a4a3`.

| Retained artifact | SHA-256 of the exact file bytes |
| --- | --- |
| [ArchLucid count receipt](evidence/fnd129-count/d5c0cc88351b4171f164076adcb526900fe992a1/ArchLucid-receipt.json) | `fdc5d848414c4b23e780ed19452c776e96f4bd29d41ef3ff506018a4c6942d04` |
| [SecureNow count receipt](evidence/fnd129-count/d5c0cc88351b4171f164076adcb526900fe992a1/SecureNow-receipt.json) | `c436bc705b5c961d024d25411a6cd167bc0130889bd83d57b558b5c02f87e36f` |
| [Count comparison](evidence/fnd129-count/d5c0cc88351b4171f164076adcb526900fe992a1/comparison.json) | `9d9a007a69feb74e238fa94f52c166850ab91a27a3de802c303d5787f322b785` |

The local run passed 12 offline producer checks for each product and 10 comparator tests. This records count agreement after shared fixture reconciliation. It does not establish hosted SQL results or authorize promotion.

## SecureNow application replay slice

The scoped [handoff workflow](../../.github/workflows/fnd128-posture-alert-handoff.yml) also runs `Fnd129SecureNowPostureReplayTests` against the actual SecureNow trend reader, canonical observation normalization and read-only alert preview. The explicit expected checkpoints are authored separately from those components. The tests cover six monthly increases with overlapping path support, duplicate evaluation and late evidence after recovery, a gap followed by partial and model-incompatible evidence, and a full history page that cannot prove completeness. An in-memory, read-only ledger boundary supplies the synthetic observations. Source ledger writes and baseline adoption are not permitted by the fixture.

This slice begins at the posture ledger read boundary. Its unit is **distinct intended-exposure assets**, not the fixture's weighted score or confirmed criticality. It neither produces a release receipt nor measures recomputation savings or delivery latency. No notification or promotion is authorized.

## SecureNow receipt-to-ledger SQL evidence

On 2026-12-06, the [focused Actions job](https://github.com/joefrancisGA/ArchLucid/actions/runs/47603609572/job/145937158771) ran `Fnd129SecureNowPostureSqlReplayTests.Sealed_captures_reconcile_lost_and_late_journal_deliveries_without_rewriting_SQL_history` at [`cd54a8b49c6953265ccf31722c11e563aef0d008`](https://github.com/joefrancisGA/ArchLucid/commit/cd54a8b49c6953265ccf31722c11e563aef0d008) (PR #9706). The `fnd129-replay.trx` record shows **1 passed, 0 failed, 0 skipped** against disposable SQL Server. See the [FND-126 evidence record](FND126_POSTURE_BASELINE_COMPARABILITY.md#evidence-and-next-gate) for the artifact pin and retention date.

With synthetic inventory witnesses, the case exercised production receipt generation and validation, capture, ledger persistence and trend evaluation. It reconciled lost and late deliveries, deduplicated repeat delivery, and checked that recovery left earlier evidence and the accepted baseline readable.

This historical result covers only that exact SQL case and revision. It does not produce release receipts, verify live Azure staging, or prove performance. The paired count-only rehearsal above is separate evidence at a narrower product boundary and must not be substituted for an exact hosted SQL artifact.

### Verified two-case SQL replay

On 2026-12-06, [run 47681034683, job 146181875110](https://github.com/joefrancisGA/ArchLucid/actions/runs/47681034683/job/146181875110) tested the exact [PR #9767](https://github.com/joefrancisGA/ArchLucid/pull/9767) head `7c9b85e7ad42c96df551ecb86919aaa05e8e4322`. The change landed in `e66a2e2046bbfc28a847b2879db80969d86a465a`. The hosted result applies to that PR revision, not to an unexecuted post-merge build.

| Exact `Fnd129SecureNowPostureSqlReplayTests` case | Executions | Outcome |
| --- | ---: | --- |
| `Sealed_captures_reconcile_lost_and_late_journal_deliveries_without_rewriting_SQL_history` | 1 | Passed |
| `Disrupted_fixture_preserves_scoped_receipts_and_matches_all_five_SQL_checkpoints` | 1 | Passed |

The [retained per-case record](evidence/fnd129-sql/7c9b85e7ad42c96df551ecb86919aaa05e8e4322/fnd129-replay-results.json) maps each result to its test and execution IDs. The [source ZIP](https://github.com/joefrancisGA/ArchLucid/actions/runs/47681034683/artifacts/16001677052) was verified against SHA-256 `826fe88f5ced4c8adca7b617df28acee0435b5ca079475b5f8bf6861b7228815` and is retained by GitHub until 2026-12-13. The member `fnd129-replay.trx` has SHA-256 `c08a69be2d03d33b781c16b59d13c004d600e23d012f79975e5bf9d9dd5c75ba`. It records two executed, two passed, and no failures or skips.

This is hosted disposable SQL evidence for receipt-backed history and all five disrupted checkpoints. It is separate from the offline modeled-asset comparisons and does not prove staging or authorize promotion.

### Verified snapshot-writer binding and SQL round-trip

On 2026-12-07, a focused **Release** run at [`86c8be2811`](https://github.com/joefrancisGA/ArchLucid/commit/86c8be2811b70069d03bbe66241ac16c2c64a302) (includes [`556e43afb4`](https://github.com/joefrancisGA/ArchLucid/commit/556e43afb49ecaa072db88cbdbb9c72abf0d3b66) from PR [#9792](https://github.com/joefrancisGA/ArchLucid/pull/9792)) executed the persistence snapshot-writer assurance slice. Command-binding coverage uses `SnapshotWriteAndAssociationQueryTests` in `ArchLucid.Persistence.Tests`. Disposable SQL round-trips use `ARCHLUCID_SQL_TEST` against the repo `docker-compose` SQL Server catalog `ArchLucidPersistenceTests`.

| Evidence lane | TRX member | Executed | Passed | Skipped |
| --- | --- | ---: | ---: | ---: |
| `SnapshotWriteAndAssociationQueryTests` (Release unit) | `snapshot-write-association.trx` | 5 | 5 | 0 |
| `InsertHeader_preserves_fractional_capture_timestamp` (disposable SQL) | `fractional-capture-sql.trx` | 2 | 2 | 0 |

| Exact `InsertHeader_preserves_fractional_capture_timestamp` input (`fractionalTicks`) | Executions | Outcome |
| --- | ---: | --- |
| `12003` | 1 | Passed |
| `20007` | 1 | Passed |

The [command-binding per-case record](evidence/fnd129-persistence/86c8be2811b70069d03bbe66241ac16c2c64a302/snapshot-write-association-results.json) maps each unit case to its test and execution IDs. Member `snapshot-write-association.trx` has SHA-256 `0abd1db41a8a6efddca8773369677cf7abd9d108de99e78be34c44e812cef87a`.

The [SQL round-trip per-case record](evidence/fnd129-persistence/86c8be2811b70069d03bbe66241ac16c2c64a302/fractional-capture-sql-results.json) maps each fractional input to its test and execution IDs. Member `fractional-capture-sql.trx` has SHA-256 `42aa43200d9f5e85539972761aeb703762dafdad7667f9d6faaecbe1474f98e6`. Each case compared the persisted `CapturedUtc` to the original input timestamp, not a value read back from SQL and reused as a baseline.

This closes the hosted-artifact gap for the #9792 fractional SQL cases at the tested revision. It is separate from the SecureNow replay SQL evidence and the offline count comparisons. It does not authorize promotion or prove staging.
