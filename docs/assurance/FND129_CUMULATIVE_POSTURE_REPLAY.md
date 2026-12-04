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

## SecureNow application replay slice

The scoped [handoff workflow](../../.github/workflows/fnd128-posture-alert-handoff.yml) also runs `Fnd129SecureNowPostureReplayTests` against the actual SecureNow trend reader, canonical observation normalization and read-only alert preview. The explicit expected checkpoints are authored separately from those components. The tests cover six monthly increases with overlapping path support, duplicate evaluation and late evidence after recovery, a gap followed by partial and model-incompatible evidence, and a full history page that cannot prove completeness. An in-memory, read-only ledger boundary supplies the synthetic observations. Source ledger writes and baseline adoption are not permitted by the fixture.

This slice begins at the posture ledger read boundary. Its unit is **distinct intended-exposure assets**, not the fixture's weighted score or confirmed criticality. It neither produces a release receipt nor measures recomputation savings or delivery latency. Still needed are a pinned SecureNow run from inventory events through receipt-backed capture and disposable SQL, an independently scoped ArchLucid producer with comparable semantics, and a reviewed invocation of the existing comparator by release custody. No notification or promotion is authorized.
