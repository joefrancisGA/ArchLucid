> **Scope** — Internal evaluation of reviewed synthetic cases for ArchLucid and SecureNow, with an optional required preflight in enrolled CD environments. An evaluator pass does not authorize production promotion.

# FND-081 severity-weighted engine promotion evaluation

FND-081 uses the pinned [FND-078 paired evaluation](FND078_PAIRED_ENGINE_EVALUATION.md) contract and reruns [FND-079 deterministic verification](FND079_DIVERGENT_FINDING_VERIFICATION.md) on the exact comparison inputs and an independently approved check bundle. It does not run an engine adapter, authenticate reviewer identities, attest where timings were measured, or change any deployed artifact.

The current [RC gate](../runbooks/RC_RELEASE_GATE.md) and the Golden Cohort fine-tuning support-ratio check are separate. The latter does not assess paired, severity-stratified correctness. Neither is changed by this evaluator. The path-filtered PR job checks the contract without requiring signed-off release evidence on ordinary PRs.

## Approve and freeze three inputs

Use canonical JSON digests from the existing FND-078 codec. The trusted custodian must obtain the policy, cohort, run, release and subsequent decision pins from the reviewed evidence pipeline. Rehashing locally generated or mismatched evidence does not establish its source.

| Document | Required data in schema version 1 |
| --- | --- |
| Policy | `policyVersion`, the required `products`, and `minCasesPerProduct`. Each severity entry contains a descending positive integer `weight`, `minPositive`, `minNegative`, `minCoverageBps`, `maxUnknownBps`, `minPrecisionBps`, `minRecallBps`, `maxPrecisionDropBps`, and `maxRecallDropBps`. The `weightedQuality` entry contains the same precision/recall floors and drop limits for the weighted result. `verificationLimits` carries the FND-079 `checks`, `work`, and `deadlineMs` budgets. |
| Cohort | `cohortVersion`, `dataClass: reviewed_synthetic`, the immutable `baselineReleaseSha`, and the baseline `engines` by product using the FND-078 engine spec. Each element of `cases` pins `caseId`, `product`, `fixtureSha256`, `checkBundleSha256`, `performanceProfileSha256`, and scoped `labels`. |
| Paired run | `targetReleaseSha`, candidate `engines` by product, and one entry per evaluated case. Supply `caseId`, FND-078 `fixture` and pair `plan`, `baseline` and `candidate` receipts, FND-079 `checks`, any `adjudications`, and `performance`. The run pin must identify this exact bundle for the candidate selected by release control. |

Every document has `schemaVersion: 1`. Both engine roles use the same fixture, evidence, scope, configuration and policy. The registered case determines the scope regardless of which findings the engines emit. A case cannot count twice under different IDs for the same product and input fingerprint. The current tool operates on reviewed synthetic data only. A synthetic marker is not a sanitizer or a tenant authorization check.

For each label, provide `family`, `scopeKey`, `identity`, independent `severity`, `truth`, `expected`, `evidenceSha256`, and `activeHeadSha256`.

- `independent_corpus` uses a reviewed evidence digest and a null active head. An expected assertion has `assertionId` and a Boolean or integer `asserted` value. A null expectation means an independently confirmed **absence of an emitted finding** in a complete partition.
- `accepted_adjudication` also requires a pinned reproducible FND-080 export in the run and the custodian's current active ledger head in the cohort. An export must match the case, fixture and exact scoped assertion. Custody must refresh the cohort when an approval is disputed or superseded. The tool does not see private ledgers or retrieve their latest heads.
- `unresolved` is not a negative label. Set expectation, evidence, and head to null. Unregistered observations are also unknown. A checked disagreement may establish an exact regression, but cannot add an unregistered label to the accuracy denominator.

Keep cohort selection, labels, weights, floors and budgets independent of the candidate. Preserve protected holdout custody. Do not turn unverified engine agreement, model preferences, or missing observations into truth. FND-082 sampling of shared blind spots is a separate source of future evidence.

The policy's `performance` object takes `minSamples` and a map of `measures`. Require `latencyMs` and optionally `peakMemoryKiB` and `costMicros`. Each measure has an absolute `maxValue` and a `maxIncreaseBps` limit, or null for no relative limit. Each run case supplies a `profile` matching the approved benchmark method and environment digest, and `baseline` and `candidate` sample arrays per measure. Collect them under equivalent conditions. The evaluator checks matching counts, sample minima, and nearest-rank p95 per case. It does not instrument the workload.

## Decision and evidence

- **Block** on an unacceptable confirmed critical change, an unresolved material critical disagreement, a pinned quality threshold breach, or a performance budget breach. For this synthetic contract, a new error on a critical slot is intolerable and every unresolved critical difference is considered material. Neither weighted gains nor other products' results can compensate. A conflict between independently pinned truth and a deterministic proof remains explicit.
- **Insufficient** if the available evidence cannot show a pass and no confirmed block takes precedence. Examples include missing or incomparable coverage, unknown critical truth, missing cases, insufficient labels, an undefined rate required by policy, or too few paired performance measurements.
- **Pass** only when all applicable checks clear. This is an advisory result. The output always contains `promotionAuthorized: false`.

Report separate per-product, per-severity precision, recall, labelled positive and negative counts, unknowns and scoped coverage. Scores use exact ratios when applying thresholds and integer basis points for display. Undefined metrics are null, never perfect. Weight true positives, false positives and false negatives before computing the aggregate per product. Evaluate that aggregate in addition to, not in place of, each stratum and hard critical rules. Sample and unknown budgets do not constitute statistical confidence intervals or a claim about unlabeled cases.

The audit output binds the decision to immutable policy, cohort, case, comparison, verification, run, candidate, and baseline digests. It records reason codes and hashed case/slot references without copying findings, evidence text, reviewer data, or raw identities. Keep the source artifacts and final pinned result in the existing release evidence custody. Digests provide linkage, not authentication.

## Run and rehearse without deployment

```bash
python3 scripts/assurance/evaluate_engine_promotion.py evaluate \
  --policy policy.json --policy-sha256 "$POLICY_PIN" \
  --cohort cohort.json --cohort-sha256 "$COHORT_PIN" \
  --run paired-run.json --run-sha256 "$RUN_PIN" \
  --target-release-sha "$CANDIDATE_SHA" > engine-promotion-advisory.json
```

`evaluate` returns 0 for pass, 1 for block or insufficient (with the audit report on stdout), and 2 for invalid input or execution failure. Preserve the result and exit status separately. Do not treat a missing file, execution error, or non-pass as approval.

```bash
python3 scripts/assurance/evaluate_engine_promotion.py rehearse \
  --report engine-promotion-advisory.json --report-sha256 "$ADVISORY_PIN" \
  --policy-sha256 "$POLICY_PIN" --cohort-sha256 "$COHORT_PIN" --run-sha256 "$RUN_PIN" \
  --target-release-sha "$CANDIDATE_SHA" --baseline-release-sha "$LAST_KNOWN_GOOD_SHA"
```

Rehearsal validates the exact pins and emits the candidate and rollback release and engine identities without deploying either. An isolated rehearsal can provide independently collected, pinned `--observations` and `--observations-sha256`. The version 1 observation document has `kind: isolated-engine-promotion-observations`, `rehearsalSha256` for the exact plan, and three stages (`before`, `afterPromotion`, `afterRollback`) with `releaseSha` and per-product `enginePins`. The verifier rejects a release marked as rolled back if any engine or configuration identity remains on the candidate. The synthetic tests verify the contract, not a real deployment.

## Required preflight for enrolled CD environments

The manual CD staging/production deploy job and staging dispatch workflow run this preflight before cloud login and before downstream deployment work. It uses the exact commit selected for release, reruns the advisory scoring for **both** products, and requires independently pinned before/promotion/rollback observations for a pass. A stale or mismatched approval, missing evidence, critical block, insufficient result, or wrong restored identity fails the job. The output is a bounded preflight receipt with outcome, digests, and reason codes where applicable. This is a prerequisite, not a replacement for protected-environment approval, existing signoff or deployment lineage.

For a protected `staging` or `production` environment, the release owner configures:

| Setting | Value |
| --- | --- |
| `FND081_ENFORCEMENT` environment variable | `required` after hosted qualification. Unset or `off` preserves current deployment behavior. |
| `FND081_EVIDENCE_RUN_ID` environment variable | The selected same-repository Actions run ID with the `fnd081-engine-promotion-evidence` artifact. Its root contains `policy.json`, `cohort.json`, `paired-run.json`, and `observations.json`. |
| `FND081_APPROVAL_PINS` environment secret | Schema version 1 JSON with `targetReleaseSha`, `baselineReleaseSha`, `policySha256`, `cohortSha256`, `runSha256`, `observationsSha256`, `approvedAtUtc`, and `expiresAtUtc`. Digests use canonical FND-078 encoding. UTC timestamps end in `Z`; approval must be current at preflight and last at most seven days. |

The evidence producer must not control the independent approval pins. Restrict environment settings and workflow dispatch refs to release authority. Do not use customer evidence in the GitHub artifact. The preflight checks approved evidence; it does not deploy either revision, produce observations, change existing emergency rollback, or enroll an environment.

Before enabling `required`, qualify the authorized evidence producer and custodian using the real isolated preproduction path. Verify a good candidate, a critical-blocked candidate that never activates, and restored artifact identity **and product behavior** after rollback. Reconcile remaining release paths including manual procedures, RC signoff, and deployment audit before claiming organization-wide enforcement. Local synthetic tests do not constitute hosted qualification.

For a read-only run over an approved preproduction evidence bundle, use the same
preflight command with `--shadow`. It requires the same independently supplied
pins and exact target revision, and writes a separate `fnd081-release-shadow`
receipt with `promotionAuthorized: false`. A passing receipt verifies observed
rollback identity. A critical block records the pinned rollback identity as
unverified, since the blocked candidate did not need to be activated. Exit codes
remain pass (0), block or insufficient (1), and invalid (2). The command does not
log in to a cloud service or change the enforcement setting.

The manual **FND-081 preproduction evidence shadow** workflow on `master`
checks the selected staging evidence run and the existing independently approved
staging pins. Run it separately for `pass-with-rollback` and
`confirmed-critical-block`, using the exact candidate and current approval
for each case. A missing bundle, an insufficient result, or a generic job failure
does not count as a confirmed critical block. The workflow publishes only the
bounded receipt. Keep staging branch access restricted to the trusted release
ref. The workflow cannot deploy or restore anything. The evidence producer
must still demonstrate restored product behavior and that the critically blocked
candidate never activated. The shadow verifier does not observe those events directly.
