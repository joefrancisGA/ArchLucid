> **Scope:** Operator runbook for the offline FND-087 dual-window, dual-ranker replay. Not live ranking, not production export authorization, and not a substitute for **G-ASSURANCE-08** representative cohort sign-off.

# FND-087 dual-window replay runbook

## Prerequisites

- Reviewed-export cohort JSON with top-level `dualWindowReplay` (see [FND087_RISK_RANKING_MATHEMATICS.md](./FND087_RISK_RANKING_MATHEMATICS.md)).
- Pin **SHA-256** of the approved cohort bytes before the first CLI run.
- Record `capacity`, both weight profiles, `rankedAt` per window, and `unionRemainderSampling.seed` before any adjudication.

## 1. Initial calibration run (blinded frame)

```bash
dotnet run --project scripts/assurance/fnd087-calibration -c Release -- \
  cohort.json --sha256 "$APPROVED_COHORT_SHA256" > report.initial.json
```

Per window, retain:

- `blindedReview.reviewerPacket` for reviewers (no rank, score, ranker, or band).
- `blindedReview.auditManifest` and `unionRemainderSampling.auditManifest` for the audit record.
- Pre-review cells only if some labels already exist; otherwise expect `topKYield` gaps until adjudication.

## 2. Independent adjudication

Reviewers return priorities using pseudonymous `caseId` only. Export a label bundle:

```json
{
  "schemaVersion": 1,
  "labels": [
    { "windowId": "before", "caseId": "top-a", "reviewPriority": true },
    { "windowId": "before", "caseId": "below-a", "reviewPriority": false }
  ]
}
```

Optional fields (`reachabilityDecisive`, etc.) apply only when the independent review actually assessed them.

## 3. Merge labels into the cohort (new pin)

```bash
python3 scripts/assurance/merge_fnd087_review_labels.py cohort.json labels.json \
  -o cohort.adjudicated.json \
  --report report.initial.json \
  --require-complete
```

The script prints a new `cohortSha256`. Re-pin before the second CLI run. Do not edit finding ids or sampling seeds after the blinded frame is fixed.

## 4. Second calibration run (interpretation)

```bash
dotnet run --project scripts/assurance/fnd087-calibration -c Release -- \
  cohort.adjudicated.json --sha256 "$ADJUDICATED_COHORT_SHA256" > report.final.json
```

Read **two comparisons** separately:

| Section | Question |
| --- | --- |
| `withinWindowComparison` per window | Did the **candidate ranker** gain or lose reviewed priorities at K vs baseline on the same queue? |
| `priorityRateEstimate` and `acrossWindowComparison` | Did the **overall priority rate** change between windows? |

If `priorityRateEstimate.status` is `inconclusive`, treat population-rate conclusions as blocked (nonempty unsampled band or incomplete union), not as zero.

## 5. Owner decisions (out of band)

- Ranker or weight changes: owner calibration under **G-ASSURANCE-08**; CLI `activationAuthorized` remains false.
- Queue-mix explanations: operational / population narrative, not automatic ranker rollback.