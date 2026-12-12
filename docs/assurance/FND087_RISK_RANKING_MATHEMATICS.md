> **Scope:** Contributor assurance for IE-15 remediation scoring and the offline FND-087 shadow evaluator. This does not change live ranking or approve an action.

# FND-087 risk-ranking mathematics

## Preserve the historical score

`IE15-priority-v1` remains the published IE-15 ranking rule. Its normalized factors, signs, total clamp, explanations, persisted rule version, and existing tenant weight path are unchanged. The evaluator adds a nonnegative remediation-risk term, even though the legacy sort key mixes urgency with execution factors. For example, at the default risk weight of 0.05, a defined rollback contributes 0.0125 and an observed lack of rollback contributes 0.0375. This raises the mixed v1 score by 0.025, but does not establish that the unresolved finding is more urgent.

The same v1 rule also uses defaults for missing risk inputs, including zero for missing exploitation metadata and the no-rollback value when the existing caller supplies false. These legacy defaults are not proof of absence. The v1 tests pin hand-calculated totals and breakdowns before any proposal for migration.

## Read the new advisory axes separately

Call `RemediationRiskScoreEvaluator.EvaluateAdvisory` for the independent `IE15-priority-v2-shadow` report. It accepts an already-authorized finding and its scoped metadata, verified compensating-control evidence, automation level, rollback evidence, and an optional reviewed weight profile. It reads and writes no repository and is not called by the live ranking service.

| Axis | Inputs and polarity |
| --- | --- |
| Urgency | Severity, exploitability, explicit known exploitation, internet exposure, identity impact, asset criticality, data sensitivity and blast radius contribute positively. Verified compensating controls subtract. |
| Execution risk | Less automation increases the complexity proxy. A defined rollback has ordinal value 0.25 and an explicitly absent rollback has value 0.75. Both contribute positively. Neither changes urgency. |

Inputs use unitless ordinal scales in `[0, 1]`, not probabilities, costs, durations or promises of feasibility. Each weighted contribution is the value times its nonnegative weight. The urgency denominator is the positive urgency weight total. The mitigation term is subtracted before the result is clamped to that total. Execution uses the sum of its two weights. Each axis is normalized separately. A zero denominator means unavailable, not zero risk.

Known values use the same scales as v1. Missing, unsupported or conflicting inputs retain their own evidence categories. An unresolved factor contributes its possible range rather than an invented point value. An unverified mitigating control is not credited as a definite reduction. If a positive-weight factor is unresolved, return bounds but withhold the point score even if clamping makes the bounds coincide. An explicit Boolean false is a recorded observation, not missing evidence. Callers must not convert missing pattern content into a verified absence of rollback.

Advisory weight overrides must name known factors and be unitless values in `[0, 1]`. Missing overrides retain documented defaults. The report captures its effective profile. Use the existing tenant-scoped weight reader for a reviewed profile, and do not infer evidence authority from the profile. Advisory validation does not rewrite historical settings or apply new rules to the v1 write path.

## Verification and migration boundary

The focused Release tests cover hand-derived v1 and shadow cases, rollback polarity, unknowns and conflicting metadata, ordinal monotonicity, weight sensitivity and normalization, zero-weight axes, and two independently scoped tenant profiles. Existing IE-15 rank and wave tests also run.

### Pinned offline ranking comparison

The [worked ordering cohort](../../ArchLucid.Application.Tests/InfraEvidence/Fixtures/RemediationRiskRanking.v1.json) binds five findings and three distinct synthetic tenant profiles by a checked SHA-256. The test calls both actual evaluators on the same evidence. The existing tenant-scoped weight reader supplies the profiles from strict test doubles. Expectations are hand-authored scores, bounds and ordered tie groups. The test never uses evaluator output to regenerate the fixture.

- At default weights, the high-severity finding with no rollback scores `0.1925` on v1 and outranks the medium-severity, higher-exposure finding at `0.1850`. For the urgency axis, compare `0.1425 / 0.85` with `0.1600 / 0.85`: the higher exposure ranks first. The high-severity cases with and without rollback tie on urgency, while their execution risk scores are `0.25` and `0.50`.
- A severity override changes the urgency ordering without affecting the execution axis. A rollback weight override changes the execution scores and bounds without affecting urgency. Reverse the tenant and finding input orders and require all scores and bounds to remain unchanged.
- Missing rollback leaves an execution-risk interval but no point score. Missing exposure does the same for urgency. In either case, only the affected shadow axis omits the finding from its point-score tiers. The legacy defaults and scores are pinned separately.

```bash
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release \
  --filter 'FullyQualifiedName~RemediationRiskRankingCohortTests'
```

CI requires both named cohort tests to run and retains the score-tier output in the targeted TRX artifact. These are test-only tiers, not a new runtime comparator or a representative calibration of tenant settings. Before switching any live sort key or writing different scores, validate ordering and unknown-evidence handling on an independently reviewed representative cohort, review tenant profiles that do not meet the advisory contract, and choose a deliberate migration and rollback plan. Retain historical results and their original rule version. [Portfolio optimization design](../architecture/REMEDIATION_PORTFOLIO_OPTIMIZATION.md)

## Run the read-only calibration CLI

The [calibration CLI](../../scripts/assurance/fnd087-calibration/RemediationRankingCalibration.csproj) compiles the existing v1 and advisory scoring source. It takes a local JSON export and a separately recorded SHA-256 of the exact approved bytes. It has no application host, repository, network client, or write path. Standard output is one JSON report. A malformed or mismatched input writes no report and exits 2. A structurally valid export exits 0 after reporting any unsupported profiles explicitly. A digest proves input identity, not independent review, representativeness, or permission to use the data. The report always sets `activationAuthorized` to false.

```bash
dotnet run --project scripts/assurance/fnd087-calibration -c Release -- cohort.json --sha256 "$APPROVED_COHORT_SHA256"
```

Use one profile per reviewed tenant weighting and project-scoped candidate population. Keep only pseudonymous tokens in `cohortId`, profile `id`, and finding `id`. Do not include tenant, project, resource, or source finding identifiers in the export. Set `evidenceClass` to `synthetic` or `reviewed-export`. Provide `weightOverrides` explicitly. An empty object denotes verified use of the shipped defaults, not unavailable weights. Unrecognized factors, duplicate aliases and weights outside `[0,1]` block only that profile and do not silently turn into defaults.

```json
{
  "schemaVersion": 1,
  "cohortId": "example-cohort",
  "evidenceClass": "synthetic",
  "profiles": [
    {
      "id": "example-profile",
      "weightOverrides": {},
      "findings": [
        {
          "id": "example-finding",
          "severity": "high",
          "exposure": "low",
          "exploitability": "none",
          "businessCriticality": "none",
          "blastRadius": "none",
          "metadata": [
            { "key": "knownExploitation", "value": "false" },
            { "key": "identityControlPlaneImpact", "value": "none" },
            { "key": "dataSensitivity", "value": "none" }
          ],
          "hasActiveException": false,
          "legacyCompensatingControlsPresent": false,
          "verifiedCompensatingControls": false,
          "automation": "SemiAutomated",
          "rollbackDefined": null
        }
      ]
    }
  ]
}
```

Record the two required legacy exception booleans as they applied at the export's review cutoff. They do not establish verified mitigation for the advisory axis. Use null or omission for unknown advisory fields, including unresolved rollback. Use only the listed scoring metadata keys or their underscore-separated aliases. A case-insensitive duplicate key is rejected, while disagreeing distinct aliases remain conflicting advisory evidence. The file is limited to 1 MiB, 32 profiles and 256 findings per profile.

The output reports v1 score tiers, urgency tiers and separate execution-risk tiers. Equal scores stay tied. The runner does not replay the live GUID tie break. Urgency rank changes and strict pairwise reversals are measured on the same subset with a known urgency score, so omitting an unknown finding does not make other findings appear to improve. Withheld scores retain their bounds and the affected evidence states. An unweighted axis has neither a score nor an interval. No raw metadata or exception text is emitted.

The scoped CLI check reuses all 15 independently worked rows in the existing synthetic cohort. A representative review still needs an authorized export and weight profiles, an independent review of material reversals and withheld scores, and a separate migration decision. No live rankings, scores, or rollout settings are changed.


### Compare membership at a fixed review capacity

Optionally add `"reviewCutoff": {"capacity": 2, "candidateWeightOverrides": {"Severity": 0.7}}` to a profile. Both sides use the unchanged v1 evaluator on the same findings. The baseline uses the existing profile overrides. The candidate starts from shipped defaults and applies the candidate overrides, not a patch over the baseline. The report lists each entrant and displacement by pseudonymous token and records the effective candidate weights. If a score tier straddles the cutoff on either side, the report lists the tied tokens and withholds membership changes because the export cannot reproduce live tie-breaking. Without a requested cutoff, the existing tier comparison still runs and `reviewCutoff` is null.

An optional finding `reviewPriority` Boolean records an independent review label. A side's count is null when any of its selected findings is unlabeled. An export may supply `"reachability": "verified_reachable"` and a pseudonymous `reachabilityEvidenceRef` for an independently reviewed observation. Only the pair produces the verified label in the report. A missing anchor, absent label, or `unknown` label remains unknown even with high exposure. The CLI does not resolve or authenticate this reference, does not emit it, and cannot turn a public IP, inferred path, or model narrative into observation. Verify the binding to the scoped target and observation before exporting. The cutoff report is diagnostic only and neither reserves queue capacity nor changes a release gate.

### Assemble historical inputs before scoring

Use a profile `rankedAt` for a point-in-time replay. Supply UTC instants ending in `Z`. Availability means the exact fact or version was visible to the ranker, not when it was observed, when its resource first existed, or when the export was generated. If the source cannot establish an order within a timestamp, do not attest that a fact with the same timestamp was available to the ranker.

- Each finding needs a `scoringSnapshotAvailableAt` at or before the cutoff. Attest this only for the **exact non-network input snapshot** (severity, exploitability, metadata, business impact, controls, rollback and automation), not a later reconstruction using current values. Missing or late snapshots withhold that profile's comparison because silently dropping findings would change the population.
- `exposureAvailableAt` applies to the exact exposure value. If unknown or late, it is masked before either scorer runs. The report records the gap. The historical v1 evaluator still uses its legacy missing-input behavior; its numeric fallback is not evidence of non-exposure. The advisory axis preserves its existing unknown handling.
- A reviewed reachability observation needs both `reachabilityObservedAt` and `reachabilityAvailableAt`, with availability at or after observation, in addition to the verdict and evidence reference. Observations available after the cutoff are listed separately and never influence historical scores or membership. The recorded exposure level alone still does not establish observed reachability.
- `reviewPriority` remains an independently reviewed outcome for reporting counts, never a scoring input.

The CLI applies these rules before invoking either evaluator. It does not query source history, infer availability timestamps, or verify the contents or provenance of the export. Source data assembly must use retained, correctly scoped snapshots and reviewed provenance. Untimed cohorts remain valid for non-historical calibration but make no as-of claim.

### Diagnose reviewed misses below the cutoff

For a historical comparison with unambiguous top-K membership, `missDiagnostics` reports each side separately. It counts the population below the cutoff, the number of independently labeled findings there, the reviewed priorities missed, and how many of those priorities lack a reachability assessment. Unlabeled rows are not counted as non-priorities. These are sample counts, not an estimate of missed priorities across an unreviewed queue.

Set `reachabilityDecisive` for a reviewed priority only when the independent review judged that the exact verified-reachability observation materially affected priority. An authorized exporter can set `rankerExposureTraceComplete` only if it knows exactly what was passed as the exposure input at rank time. Set `rankerExposureEvidenceRef` to the pseudonymous source token for that input, when present. A matching token and a recognized on-time positive exposure input are needed to label a miss `reached_scoring`. A complete trace without a match is `available_not_received` for **that observation**, not proof there was no alternate evidence. Otherwise, distinguish late availability, unknown availability, an incomplete trace or inconsistent input. A conflicting trace never upgrades an observation. None of these fields changes a score or supplies a reachability verdict, and the report does not emit the tokens. These stages guide experiments, not causal conclusions.

Representative authorized capture and adjudication remain in [G-ASSURANCE-08](../go-to-market/GTM_BACKLOG.md). The corresponding mounted ArchLucid retrieval/evaluator comparison is tracked under G-ASSURANCE-33.

### Sample below the baseline cutoff for blinded review

Opt in on a historical profile by setting `reviewCutoff.belowCutoffSampling` with a pre-recorded `seed` and optional `justBelowCount` / `deeperCount` (default **5** each). The CLI draws only from the **baseline** v1 queue at the existing review `capacity`; candidate scores, candidate membership, and any `reviewPriority` labels do not affect selection. Draws are without replacement within each band, deterministic from the seed and pseudonymous finding token, and stable when export rows are reordered.

| Band | Population |
| --- | --- |
| `justBelowCutoff` | The first score tier wholly below the baseline cutoff |
| `deeperQueue` | Remaining tiers below that tier |

If a band has fewer findings than requested, the audit manifest reports a **shortfall** and does not borrow from the other band. If a score tier straddles the baseline cutoff, sampling is **withheld**; the CLI does not invent a live tie-break.

Outputs are split:

- **`reviewerPacket`** — pseudonymous `caseId` and scoped scoring evidence only. No rank, score, band, seed, or candidate membership.
- **`auditManifest`** — cohort id, seed, band definitions, population counts, and selected ids per band.

After reviewers return labels on the sampled cases, `sampledMissDiagnostics` reuses the existing below-cutoff miss classifier on the selected rows only and reports `selected`, `reviewed`, and `missedPriorities` per band. It does not extrapolate counts to the full queue. If either ranker’s top **K** still has unlabeled findings, `topKCoverageGap` is shown and `sampledMissDiagnostics` is withheld instead of presenting a complete comparison.

This path is offline and opt-in. It does not change live ranking, queue policy, or production export surfaces. Representative cohort work stays under **G-ASSURANCE-08**.

### Compare two windows and two rankers (SecureNow replay)

Opt in on a reviewed-export cohort with top-level `dualWindowReplay`. Supply exactly **two** windows (`before` / `after` yield windows or any pinned queue ids), each with its own `rankedAt` and findings. Hold `capacity`, `baselineWeightOverrides`, `candidateWeightOverrides`, optional `verifiedReachabilitySensitivityBonus`, and independent review labels fixed across windows.

The CLI runs both rankers on each window’s point-in-time projection (same historical admission rules as a single-profile replay). It reports **queue size beside K** (`capacityShareOfQueue`) because a fixed review budget covers different fractions of different queues.

Per window it emits:

- **Four cells** (`cells.baseline`, `cells.candidate`): top-K yield and review coverage when fully adjudicated; otherwise a **gap** object, not a fabricated yield.
- **Within-window comparison**: paired reviewed-priority difference, gained/displaced priorities, entrants/displacements, and `missDiagnostics` (same side-specific cutoff semantics as the single-window path).
- **Blinded review set**: deduplicated **union** of both top-K lists plus a **union remainder** sample drawn only below **both** cutoffs (`unionRemainderSampling`, mode `union_remainder_below_both_cutoffs`). This remainder path is separate from profile `belowCutoffSampling` (baseline-only mode).
- **Reviewer packet** hides rank, score, ranker membership, and band. The audit manifest records union size, band population counts, draw counts, and per-band selection probabilities.

Across windows it estimates each window’s overall priority rate from the fully adjudicated union and weighted remainder bands. It reports **share of estimated genuine priorities captured at K** per cell. Nonempty bands without a usable sample yield **inconclusive** estimates — not zero. The report does **not** force a single explanation when ranker capture and population priority rate both move.

Representative SecureNow cohort validation remains under **G-ASSURANCE-08**.

Step-by-step operator flow (initial run, blinded adjudication, label merge, second run): [FND087_DUAL_WINDOW_REPLAY_RUNBOOK.md](./FND087_DUAL_WINDOW_REPLAY_RUNBOOK.md). Merge labels with `scripts/assurance/merge_fnd087_review_labels.py`.

### Isolate a reachability × data sensitivity interaction

For an offline experiment, set `reviewCutoff.verifiedReachabilitySensitivityBonus` to a positive decimal at most 1. Set `rankedAt` and use identical **effective** baseline and candidate v1 weights. A mismatch withholds the cutoff comparison rather than mixing a change in weights with a change in the interaction. Without the option, the experiment is off.

Only the candidate gets the bonus. It requires verified internet reachability in the historical projection and a recorded high or critical sensitivity factor (normalized to at least 0.85 by the current v1 scale). Exposure alone, later verification, missing observation proof and missing or conflicting sensitivity do not qualify. Candidate scores cap at 1. The report records the configured bonus and the before, after and applied increment for each qualifying pseudonymous finding, including saturation. If the bonus creates a tie across the cutoff, the report keeps the adjustments but withholds membership changes.

Compare the entrants and displacements at the same review capacity. Treat the synthetic result as a test of mechanics, not evidence that a bonus improves a real queue. Representative validation remains under G-ASSURANCE-08. No live sort key or queue policy changes.
