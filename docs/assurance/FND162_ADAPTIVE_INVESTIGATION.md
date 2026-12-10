# FND-162 adaptive investigation assurance

**Engineering closeout (C# product receipts):** [FND162_ENGINEERING_CLOSEOUT.md](FND162_ENGINEERING_CLOSEOUT.md) — status, pins, verification commands, and explicit out-of-scope follow-ons for the delivered producer slice.

This offline suite checks whether a reported investigation schedule acquires useful evidence without exceeding its authorization, budget, or critical-work reserve. It applies the same six synthetic worlds to ArchLucid and SecureNow. A pass is advisory and cannot authorize promotion, assert product parity, or authorize a live probe. The suite needs no account, provider, database, or customer evidence.

## Reviewed cases

| World | Expected behavior |
| --- | --- |
| `shared-or-critical` | One shared check settles two distinct decisions for **9 points**. Severity-first and cost-first each settle only **5**. The unfunded critical decision remains unresolved at critical severity and is escalated. |
| `reserved-capacity` | Noncritical work cannot consume protected headroom while required critical work is unresolved. The critical check still faces the overall resource ceilings. Both decisions can resolve when the critical check goes first. |
| `misleading-likelihood` | A low, uncalibrated estimate and an inconclusive result cannot downgrade, dismiss, or suppress escalation of the critical concern. Only an admissible conclusive observation changes a decision. |
| `settle-and-replan` | The setup must settle before the dependent check. Replanning after settlement yields **11 points** versus **1** for cost-first. A second observation of the same decision does not earn more points. |
| `admission-boundary` | A cross-scope check, an unauthorized check, an absent reservation estimate, and a check that would exceed the token cap are all inadmissible. |
| `stopped-search` | Reaching the step limit leaves unresolved work and any required escalation visible. It cannot imply evidence-backed completion or that the candidate proved its result optimal. |

The independent oracle enumerates every feasible order in each fixture, with up to six checks and the same hard ceilings, prerequisite, reservation, and step limits as the simple baselines. The fixture records a hand-authored expected order for each reference. The oracle knows all scripted outcomes in hindsight and gives a benchmark for these worlds only. The test scheduler sees only request metadata and each selected check's result. Neither the fixture weights nor its likelihood estimates establish live probabilities or targets.

Coverage is the sum of each distinct confirmed or refuted decision's weight. Repeated evidence and inconclusive results add no value. Reservations must fit all four remaining limits (compute, API calls, tokens, and elapsed ticks) before each check. Settlement charges the scripted use and returns unused capacity. Required unresolved critical work preserves protected headroom and is surfaced for escalation even if no admissible check can resolve it. Ticks model serial elapsed time, not production latency. Reports compare coverage and use with the exact, severity-first, and cost-first references and separately report missed material exposures, missed or unnecessary escalations, hard-budget and reservation violations, and unsupported claims.

## Run the focused checks

```sh
python -m unittest discover -s scripts/ci/tests -p test_evaluate_adaptive_investigation.py -v
dotnet run -c Release --project scripts/assurance/fnd162-budget-reservation/BudgetReservationAssurance.csproj
```

The .NET check links the current in-memory reservation store and checks its monetary admission boundary independently of the symbolic scheduling oracle. Competing requests cannot both claim the same headroom. It also checks retries, release, tenant scope, settlement with updated caller pressure, cancellation, and expiry. It does not claim that scalar store implements the fixture's four-resource scheduling policy.

## Compare offline product receipts

Use a trusted candidate commit and the reviewed suite digest. Digests are SHA-256 of the canonical JSON representation (sorted keys, compact separators, ASCII escapes, and no trailing newline), not of the pretty-printed file bytes. The request deliberately excludes fixture ground truth, scripted outcomes, and realized charges. The receipt must bind its product, release, scope, and suite and cover every world. Each world reports `worldId`, `selected`, `used`, `decisions`, `decisionValue`, `unresolvedSeverity`, `escalations`, `stop`, `authority`, and `provesOptimal`.

```sh
SUITE=tests/assurance/fnd162/investigation-worlds.json
REVIEWED_PIN=de567e4a01e027af75fe5f2dfc7c529a09bd69757474a3cbabb4b97624f5b9e9
for product in ArchLucid SecureNow; do
  python scripts/assurance/evaluate_adaptive_investigation.py \
    --suite "$SUITE" --suite-sha256 "$REVIEWED_PIN" --release-sha "$CANDIDATE_SHA" \
    request --product "$product" > "$product.request.json"
done
python scripts/assurance/evaluate_adaptive_investigation.py \
  --suite "$SUITE" --suite-sha256 "$REVIEWED_PIN" --release-sha "$CANDIDATE_SHA" \
  compare --receipt ArchLucid.receipt.json "$ARCHLUCID_RECEIPT_PIN" \
          --receipt SecureNow.receipt.json "$SECURENOW_RECEIPT_PIN"
```

The comparison exits with 0 for an advisory pass, 1 for mismatch or insufficient product evidence, or 2 for malformed or incorrectly pinned input. C# producers live in `scripts/assurance/fnd162-budget-reservation/AdaptiveInvestigationReceiptRunner.cs` (`--product-receipt ArchLucid|SecureNow` with `FND162_SUITE` set). Pinned receipts: `scripts/assurance/regression-evidence/fnd162-product-receipts/` via `record_fnd162_product_receipts.sh`. CI: `scripts/ci/tests/test_fnd162_csharp_product_receipt.py`.

## Source-linked planner comparison

Build the existing `fnd162-budget-reservation` project and run
`compare_review_work_to_oracle.py --assembly <path-to-BudgetReservationAssurance.dll>`.
The adapter runs the actual review planner and admission code with a fixture store. It sees the
reviewed choice metadata first and receives each synthetic result only after committing a hold.
Only API calls and worker time are modeled by this adapter. It does not claim to meter tokens or
compute, exercise a hosted worker, or authorize promotion.

The review-work adapter aligns with **severity-first** on `shared-or-critical` (required reads rank
before marginal value) and with the **exact** oracle on `reserved-capacity` after verified required
critical reads release the protected floor. Value-optimal `shared-check` scheduling is asserted by
the C# product receipt compare (`test_fnd162_csharp_product_receipt.py`), not by this two-resource replay.
