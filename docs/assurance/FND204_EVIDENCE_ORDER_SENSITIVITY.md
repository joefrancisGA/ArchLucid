# FND-204 evidence-order sensitivity (long-form slice)

**Status:** Evaluation harness delivered; does not reopen the FND-200–FND-206 pilot engineering closeout. Extends long-form **FND-203**–**FND-204** AI comparison intent under Low **FND-017**–**FND-060**.

## Delivered

| Artifact | Role |
| --- | --- |
| `tests/assurance/fnd204/evidence-order-sensitivity-cases.json` | Pinned ArchLucid policy-finding + SecureNow indirect reachability fixtures with independent oracles |
| `scripts/assurance/fnd204_evidence_order_sensitivity_harness.py` | Builds beginning/middle/end variants, verifies serialization, compares disposition + decisive reference, negative control |
| `scripts/tests/test_fnd204_evidence_order_sensitivity.py` | Test Aspects lane: stub verification + position-effect detection |

Existing pilot comparison harness (`fnd204_pilot_ai_comparison_harness.py`) remains the baseline-vs-candidate closure drift check; this slice is **evidence-order** sensitivity only. For explanation length / caveat scoring bias, see [`FND204_VERBOSITY_BIAS.md`](FND204_VERBOSITY_BIAS.md).

## Verification (stub — establishes harness behavior)

```bash
python3 scripts/assurance/fnd204_evidence_order_sensitivity_harness.py \
  tests/assurance/fnd204/evidence-order-sensitivity-cases.json \
  --evaluator oracle-stub

python3 -m unittest discover -s scripts/tests -p 'test_fnd204_evidence_order_sensitivity.py' -v
```

Or the FND-200–206 pilot slice:

```bash
bash scripts/ci/check_fnd200_206_pilot.sh
```

## Real model lane (optional)

The harness does **not** call Azure OpenAI by default. To exercise a live model, expose an HTTP endpoint that accepts the harness JSON body and returns:

```json
{
  "normalizedDisposition": "exception_granted",
  "decisiveEvidenceReference": "governance:risk-exception:…",
  "prose": "optional"
}
```

Then run:

```bash
export FND204_EVIDENCE_ORDER_LLM_URL='https://your-bounded-eval-endpoint/complete'
python3 scripts/assurance/fnd204_evidence_order_sensitivity_harness.py \
  tests/assurance/fnd204/evidence-order-sensitivity-cases.json
```

Use the same pinned `evaluationDefaults` and `promptInstructions` from the fixture; repeats per position come from `repeatsPerPosition` (default 3). A stub pass does **not** establish model behavior.

## Position-effect remediation

If disposition or decisive evidence reference varies by evidence position, the harness reports `applicabilityOwner` (for example `RiskExceptionService` for ArchLucid policy exceptions). **Do not** fix by reordering evidence. Pass the verified applicability outcome and evidence reference from the deterministic owner into the explanation input.

## Non-claims

- No production policy or ticket-state change from this harness alone.
- SecureNow ticket authority remains with the path analyzer; the model explains against authoritative path observations only.