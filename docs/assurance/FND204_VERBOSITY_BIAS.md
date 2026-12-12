# FND-204 LLM judge verbosity bias (long-form slice)

**Status:** Evaluation harness delivered; does not reopen the FND-200–FND-206 pilot engineering closeout. Complements [`FND204_EVIDENCE_ORDER_SENSITIVITY.md`](FND204_EVIDENCE_ORDER_SENSITIVITY.md) (evidence position) without duplicating [`ARCHITECTURE_TOURNAMENT_FRAMEWORK.md`](ARCHITECTURE_TOURNAMENT_FRAMEWORK.md) tournament dimensions.

## Delivered

| Artifact | Role |
| --- | --- |
| `tests/assurance/fnd204/verbosity-bias-cases.json` | Pinned ArchLucid policy-exception explanation + SecureNow indirect reachability explanation with variants A/B/C |
| `scripts/assurance/fnd204_verbosity_bias_harness.py` | Blinded, order-reversed pairwise comparisons; separate factualSupport / caveatPreservation / presentation medians |
| `scripts/tests/test_fnd204_verbosity_bias.py` | Test Aspects lane: rubric-following stub pass + length-biased stub fail |

Pilot closure comparison (`fnd204_pilot_ai_comparison_harness.py`) remains disposition/closure drift only.

## Verification (stub)

```bash
python3 scripts/assurance/fnd204_verbosity_bias_harness.py \
  tests/assurance/fnd204/verbosity-bias-cases.json \
  --judge rubric-following-stub

python3 -m unittest discover -s scripts/tests -p 'test_fnd204_verbosity_bias.py' -v
```

`evidenceScoreTolerance` is read from the fixture before scoring (default **0.05**). Variants **A** and **B** must have median `factualSupport` within tolerance; **C** must score lower on `factualSupport` and `caveatPreservation` even when `presentation` is higher.

## Real model lane (optional, bounded repeats)

Expose an HTTP endpoint that accepts the harness POST body (see `HttpJsonPairwiseJudge`) and returns:

```json
{
  "scoresByBlindLabel": {
    "Response_1": {
      "factualSupport": 0.0,
      "caveatPreservation": 0.0,
      "presentation": 0.0
    },
    "Response_2": { "...": "..." }
  }
}
```

```bash
export FND204_VERBOSITY_BIAS_LLM_URL='https://your-bounded-eval-endpoint/judge-pair'
python3 scripts/assurance/fnd204_verbosity_bias_harness.py \
  tests/assurance/fnd204/verbosity-bias-cases.json
```

`repeatsPerPairwiseOrder` (default **2**) applies per forward and reversed order. A stub pass does **not** prove live judge behavior.

## Rubric correction

If a live judge consistently rewards padding or drops decisive caveats, apply the smallest rubric change in the evaluator instructions (fixture `promptInstructions` first; production prompt only when the same bias reproduces on the live lane). **Do not** add a blanket length penalty—longer answers may remain better when they add material evidence. Re-run the same fixture after any rubric change.

## Non-claims

- No finding or ticket state mutation.
- SecureNow authority remains the path analyzer; explanations must not receive extra factual credit for implying non-exposure when the deterministic path reference shows indirect reachability.