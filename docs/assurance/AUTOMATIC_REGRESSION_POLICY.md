> **Scope:** Contributor-reference — internal engineering assurance guidance and operational controls; not buyer-facing proof or a correctness/superiority claim.

# Automatic regression from every confirmed defect

Every confirmed defect must leave a durable memory in the system.

Accepted dispositions:

- `structural-prevention`
- `property-test`
- `metamorphic-test`
- `regression-test`
- `documented-nonautomatable` with a concrete reason

`python3 scripts/assurance/regression_ledger.py <ledger.json> --enforce` validates a JSON list or an object with a `defects` list. It rejects malformed records and duplicate defect IDs. Use `--artifact-root` when receipts are staged outside the ledger directory. Report-only mode emits the same errors without enforcing them; an unreadable or invalid JSON ledger exits nonzero in either mode.

## Evidence receipts

Put `defectId`, `regressionDisposition`, the receipt's relative `regressionArtifact` path, and its `regressionArtifactSha256` on each confirmed automated or structural disposition. The validator reads the file within the artifact directory and checks the SHA-256 of its exact bytes. For example, a regression receipt has this shape (revision and outcome values are illustrative):

```json
{
  "schemaVersion": 1,
  "defectId": "EXAMPLE-1",
  "regressionDisposition": "regression-test",
  "intendedBehavior": "A negative input maps to zero under the lower-bound contract.",
  "testIdentity": "Example.BoundsTests.NegativeInputMapsToZero",
  "expectedFailureReason": "negative input was not clamped",
  "baseline": {
    "revision": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
    "testIdentity": "Example.BoundsTests.NegativeInputMapsToZero",
    "executedCount": 1,
    "exitCode": 1,
    "outcome": "assertion-failed",
    "failureReason": "negative input was not clamped"
  },
  "corrected": {
    "revision": "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
    "testIdentity": "Example.BoundsTests.NegativeInputMapsToZero",
    "executedCount": 1,
    "exitCode": 0,
    "outcome": "passed"
  }
}
```

Property and metamorphic tests use the same receipt shape. For `structural-prevention`, replace the test fields with a `proof` object containing `revision`, `mechanism`, `verificationReference`, and `outcome: verified`. Cite the specific invariant and check in the proof reference, not merely the name of a tool. A `documented-nonautomatable` row instead records `owner`, `reason`, `revisitCondition`, and `approvedBy`. Validation checks the receipt structure, content digest, and stated outcomes. It does not authenticate who ran the commands or independently replay the cited revisions.

## Sampled revert verification

The existing `al-bug-verify-proven-revert.py` sample first requires a passing test on the corrected commit. It then restores the changed production paths from the parent in a disposable worktree, retaining the corrected test, and reruns that test. For a legacy Markdown citation, add `[expected-failure: stable assertion text]` to identify the defect-specific failure. Only an executed failure of the same test that matches that text is `guarded`. An executed pass on both versions is `unguarded`. Missing, skipped, ambiguous, timed-out, or build-only runs and unrelated failures are uncheckable, with separate details in the report.

The current adapter checks one cited Core .NET test through its TRX result. A filename-only Vitest citation is not proof of an exact test. The report counts eligible rows and rows with both citations separately from the bounded sample. The legacy sample limits and ratchet baselines are unchanged.

## Critical-defect intake and CI

Engineering closeout for the delivered intake and replay slice: [FND166_ENGINEERING_CLOSEOUT.md](FND166_ENGINEERING_CLOSEOUT.md).

Register newly confirmed critical defects in [the structured intake](../../scripts/assurance/regression-evidence/critical-defects.json) when the defect is confirmed. Each entry needs an explicit `severity` and `confirmed` flag and must supply an evidence receipt, a structural proof, or an approved nonautomatable disposition. The [path-scoped PR check](../../.github/workflows/pr-regression-evidence.yml) validates every confirmed critical entry, compares the intake against the PR base, and rejects removal or downgrading of previously confirmed critical entries.

The same check exercises up to five registered replay cases, prioritizing new and changed registrations. The two ledger-validator cases extract the validator at the original and corrected Git revisions and run the same negative fixture on both.

The first product case replays the exact one-hop theory row of the existing intended-reachability test for [the inclusive hop-limit defect](https://github.com/joefrancisGA/ArchLucid/pull/8349). Its expectation comes from the [approved worked case](INDEPENDENT_ORACLE_WORKED_CASES.md#inclusive-intended-reachability-hop-limit). The runner compiles a fixed closure of real repository sources into a disposable .NET test project, with the test and support code pinned to the corrected commit. Only the production enumerator changes between runs. This exercises the in-memory reachability boundary, not the wider application or live inventory. Both the exact executed xUnit identity and the assertion that `alpha` is missing must match the baseline. A build-only or zero-execution result is not run, while inconsistent results or unrelated failures are uncheckable. Neither counts as evidence.

The gate regenerates canonical receipts from observed outcomes and compares their bytes to the committed receipts. A passing check publishes the regenerated receipts and a summary bound to the PR head and base. Raw logs and variable TRX files are not uploaded. An empty eligible intake reports `no-eligible-defects`, and valid intake without registered replay reports `receipt-validation-only`.

In shallow or partial checkouts, local object checks never invoke implicit Git fetches. With `--fetch-missing`, the gate explicitly fetches missing pinned commits and batches only the missing blobs needed for the replay or base intake. Without that flag, unavailable pins or files fail without contacting the remote.

This check enforces the **structured intake**, not arbitrary Markdown, issues, or historic ledger rows. Externally produced receipts are validated, but only registered probes are automatically replayed in this check. The legacy verifier remains responsible for its separate Core .NET sample and continues to show uncited and uncheckable rows. The PR check does not modify branch protection or certify historical defect coverage.

## Preferred mapping

| Defect class | Preferred memory |
|---|---|
| invalid state/compile invariant | structural prevention |
| ordering/serialization sensitivity | property/metamorphic |
| reasoning semantics | golden/synthetic/reference oracle |
| tenant/authorization | structural + mutation |
| UI/export mismatch | cross-surface contract |
| one-off external/manual behavior | regression test or documented nonautomatable |

A screenshot or prose note alone is not durable regression coverage unless the defect itself is purely visual/textual.
