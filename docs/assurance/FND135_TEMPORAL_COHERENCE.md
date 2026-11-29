# FND-135 temporal-coherence regression assurance

This first FND-135 slice is an offline check with two reviewed synthetic timelines. It follows the [FND-129 independence convention](FND129_CUMULATIVE_POSTURE_REPLAY.md), reuses the FND-078 bounded JSON and pinning helpers, and uses the existing FND-086 graph walk and independent transitive-closure reference on each time slice. It does not read customer data, send traffic, change production, or authorize release.

## Reviewed timelines

| World | Hand-written expected result |
| --- | --- |
| Never coexisted | The two required relations are valid in `[0, 4)` and `[4, 9)`. A timeless union connects the graph, but there is no common tick, including the touching boundary. A replayed old observation must not resurrect it. |
| Short-lived exposure | Both relations overlap only in `[3, 5)`. Checkpoints at ticks 4 and 5 are unknown because observation 2 is missing, even though observation 3 arrives. When observation 2 arrives twice at tick 6, both evaluations recover the same historical interval without extending it or counting it twice. A later checkpoint still reports the historical interval, not current exposure. |

Validity and output intervals are half-open integer tick ranges. A checkpoint covers ticks 0 through its `at` tick. Its synthetic `throughSequence` watermark names the complete prefix expected at that checkpoint. It is fixture input, not proof of real collector completeness. An undelivered sequence means `unknown`, never absence. `not-observed` is limited to the supplied synthetic history. `verified` reports the supported historical intervals, which may already have ended.

## Compare evaluation receipts

The suite pin is the SHA-256 of canonical FND-078 JSON, as are receipt pins. The review pin for the checked-in suite is `ac87d44fb16f868dbf57a6212d92e60550417c915dc7b5afab3948f03bf4667c`.

```sh
harness=scripts/assurance/evaluate_temporal_coherence.py
suite=tests/assurance/fnd135/temporal-worlds.json
python "$harness" --suite "$suite" --suite-sha256 "$REVIEWED_SUITE_PIN" \
  --release-sha "$CANDIDATE_SHA" --product SecureNow request --mode full > full-request.json
python "$harness" --suite "$suite" --suite-sha256 "$REVIEWED_SUITE_PIN" \
  --release-sha "$CANDIDATE_SHA" --product SecureNow request --mode incremental > incremental-request.json
python "$harness" --suite "$suite" --suite-sha256 "$REVIEWED_SUITE_PIN" \
  --release-sha "$CANDIDATE_SHA" --product SecureNow compare \
  --receipt full-receipt.json "$FULL_PIN" --receipt incremental-receipt.json "$INCREMENTAL_PIN"
```

The requests contain the graph, delivery batches, watermark, and context, but no independent truth or expected outputs. Each caller returns the same `schemaVersion`, `scope`, `suiteSha256`, `releaseSha`, `product` and `mode` header and replaces `worlds` with rows containing `worldId` and `checkpoints`. Each checkpoint returns `at`, `decision`, and `intervals`. Use a reviewed producer for each evaluation mode. Pins bind bytes, not execution or publisher authority.

A difference, including a wrong interval with the right decision, blocks the comparison. Missing modes are insufficient and malformed or mismatched evidence is invalid. Exit codes are 0 for advisory pass, 1 for blocked or insufficient evidence and 2 for invalid evidence. Reports count false and missed verified checkpoints and unsupported conclusions during incomplete coverage. First matched detection latency measures synthetic ticks from the start of the first verified interval to the first matching checkpoint. It is not production latency, and repeated checkpoint counts are not distinct incidents.

Run the focused suite with:

```sh
python -m unittest discover -s scripts/ci/tests -p test_evaluate_temporal_coherence.py -v
```

The suite checks hand-written results against independent closure, drives the existing graph walk through full and incremental **test-only** producers, and rejects implementations that merge all times, discard historical evidence, or promote gaps to absence. It does not exercise a production temporal pipeline. Product receipts and the remaining FND-135 scenarios, including bounded recollection, maintenance, nonconvergence and authority gates, still need separate verification.
