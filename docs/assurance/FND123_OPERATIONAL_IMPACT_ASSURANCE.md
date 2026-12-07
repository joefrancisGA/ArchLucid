# FND-123 operational impact assurance

This offline, test-only increment uses the [synthetic-world independence convention](../library/SECURENOW_SYNTHETIC_AZURE_WORLDS.md) and reuses the [FND-078 canonical JSON and pin verification](FND078_PAIRED_ENGINE_EVALUATION.md) convention. It does not collect provider data, execute remediation, mutate customer environments, or authorize release.

## Independent expectations

The [checked-in worlds](../../tests/assurance/fnd123/operational-worlds.json) contain hand-written expected service states, critical-outage bounds, and safety outcomes. An independent bounded reference checker enumerates every combination of unresolved availability inputs. All consumers of a shared provider use the **same** availability assignment. Each service needs all its dependency groups, and each group needs at least one surviving alternative. Directly removed resources are down. Cycles and references to undeclared nodes are unsupported by this bounded reference, not considered safe. Represent incomplete topology explicitly with an unknown dependency.

| Case | Expected outcome |
| --- | --- |
| Billing worker loss | Billing is out, with one critical outage. |
| Order cascade | The ledger and checkout fail, but the independent support path remains up. |
| Independent secondary | Losing the primary does not interrupt orders. |
| Unobserved secondary | Orders may or may not remain up. The outage bound is zero to one. |
| Rollback unavailable | The change is unsafe even without modeled downtime. |
| Protected service | Losing payments violates a hard constraint despite staying within the numeric outage budget. |
| Shared unknown provider | Two services may fail together. Unknown approval also prevents a safe assessment. |

A failed prerequisite or hard constraint is unsafe in the applicable world. Missing prerequisites or mixed outcomes across feasible worlds remain unknown. This is not a general-purpose graph or risk engine.

## Compare and hold

Use the exact reviewed suite and a **separately produced** candidate prediction bundle. Do not create candidate outputs by copying expectations or by running the oracle. The tests do this only for positive and mutated negative controls of the checker, not to establish product correctness.

- The prediction has `schemaVersion: 1`, `scope`, `suiteSha256`, `releaseSha`, `capturedUtc` and `cases`. Each result has `caseId` and `impact` with `services`, `criticalOutages` (lower and upper bound), and `safety`. Predictions must match the complete service set for each case.
- Digests are SHA-256 over FND-078 canonical JSON. Inputs and their expected digests should come from reviewed release evidence custody. A digest binds bytes, not author identity or collection authorization.
- Any difference in a fixture's three assurance outputs blocks. Missing cases give an insufficient result, never a pass. An independently observed outage on a critical or protected service that a safe prediction said was available also places a hold. Do not interpret a hold as proof the change caused the outage.

```sh
python scripts/assurance/evaluate_operational_impact.py \
  --suite tests/assurance/fnd123/operational-worlds.json --suite-sha256 "$REVIEWED_SUITE_PIN" \
  --prediction candidate-impact.json --prediction-sha256 "$CANDIDATE_PREDICTION_PIN" \
  --release-sha "$CANDIDATE_SHA"
```

Exit codes are 0 for this offline check passing, 1 for blocked or insufficient, and 2 for invalid or unreadable input. A report always says `promotionAuthorized: false`. A release caller should hold on anything other than an exact, pinned pass. The focused PR workflow checks the fixture and fail-closed behavior independently of the product.

To rehearse that caller decision without changing a release rule, pass the same arguments to
`scripts/assurance/preview_operational_impact_release.py`. It re-evaluates the pinned inputs and
prints `would_hold` (exit 1) for missing, invalid, different-revision, incomplete or regressed evidence.
An exact pass prints `no_hold_from_this_check` (exit 0). Neither result authorizes promotion, and the
preview does not consume a precomputed pass report as an authority signal.

For an explicitly nominated RC, the existing strict signoff command can enforce this check using
`--require-operational-impact` and an independently supplied candidate SHA, suite path and pin,
and prediction path and pin. It adds an impact hold without changing the existing signoff checks.
The automated RC workflow does not opt in by default. See the [strict RC runbook](../runbooks/RC_RELEASE_GATE.md#fnd-123-impact-evidence-for-a-nominated-rc).

## Compare authorized observations when available

Pass both `--observations` and `--observations-sha256` for the reviewed, scoped bundle. It contains `schemaVersion: 1`, `scope`, `predictionSha256`, `windows` (ordered non-overlapping `baseline` and `current` UTC ranges), and `records`. Each record identifies `caseId`, `service`, `changeId`, `evidenceSha256`, `observedUtc`, and `state`. Observations must be subsequent to the bound prediction timestamp and within one of the declared windows. A change-and-service pair and evidence digest cannot be counted twice. Use the same scope, evidence collection criteria and comparable case mix in both windows.

The report preserves predicted versus observed state, evidence pins, known and unknown outcome counts, and the difference in mismatch rates in basis points. An undefined rate or drift is null, not zero. Changes in sample mix can change the rates. Neither an agreement nor a mismatch establishes causation or certifies safety. No independently authorized post-change data is bundled. Tests exercise synthetic observation records. Pinned mix-shift scenarios live in [`tests/assurance/fnd123/observation-windows.json`](../../tests/assurance/fnd123/observation-windows.json).

## Run a candidate runtime adapter

The adapter runner invokes a trusted local candidate executable and immediately evaluates the resulting predictions. It sends the exact reviewed synthetic inputs but never sends the expected outcomes or oracle results. It does not substitute an old assessment engine or synthesize a prediction when the product cannot produce one.

1. Build an offline adapter against the candidate runtime and retain it with reviewed release evidence. Supply the reviewed artifact's raw file SHA-256 and candidate Git revision independently. If it has sidecar dependencies, the release builder must attest those as well. The runner only checks the named file, not its dependency closure or its claimed origin.
2. Read one canonical JSON request from standard input. It has `schemaVersion: 1`, `scope: "fnd123-synthetic-operations"`, `releaseSha`, `suiteSha256`, `nonce`, and `cases`. Each case contains only `caseId` and `inputs`. Translate those inputs to the read-only operational graph, proposed change and safety APIs. Do not read the suite or invoke the assurance evaluator to generate predictions.
3. Return exactly one JSON response on standard output with `schemaVersion: 1`, `requestSha256` (SHA-256 of the exact standard-input bytes, including the one-time nonce in the request), and `cases`. Each result uses the prediction-row format above. Omit cases the runtime cannot evaluate. Omissions cannot pass.
4. For Python executables, use `operational_impact_adapter_protocol.serve(predict)` for the wire framing. Inject a read-only `predict(case_id, inputs, release_sha)` callback that maps the inputs into actual runtime calls and returns an impact mapping or `None` if unsupported. Other languages can implement the same JSON contract.
5. Capture the report and optionally retain its separate prediction bundle. Use the report's `predictionSha256` as the pin when subsequently comparing authorized observations. A runner report includes `adapterRun.adapterSha256` and `adapterRun.requestSha256`.

```sh
python scripts/assurance/run_operational_impact_adapter.py \
  --suite tests/assurance/fnd123/operational-worlds.json --suite-sha256 "$REVIEWED_SUITE_PIN" \
  --release-sha "$CANDIDATE_SHA" --adapter "$REVIEWED_ADAPTER" --adapter-sha256 "$ADAPTER_PIN" \
  --prediction-out candidate-impact.json
```

The runner checks the executable pin before and after execution, uses a temporary working directory and a minimal environment, and bounds time and JSON output. It does not sandbox the executable or its subprocesses. Run only trusted offline builds in a network-disabled CI environment with no customer access. The runner uses the same exit codes as the evaluator. A wrong artifact pin, invalid response, timeout, or process failure exits 2 without a passing report. An optional prediction output path must not exist. Tests use a separately launched synthetic test double to check the wire contract and genuine process failures, not to claim runtime accuracy.

## Application APIs and compiled candidate

`OperationalImpactEvaluator.Assess` evaluates a single, already scoped dependency snapshot without querying inventory or contacting a provider. Every required group needs one surviving alternative. The model returns per-service availability and bounds on total critical outages after the proposed removal. It propagates optimistic and pessimistic assignments over the dependency graph. The monotonic dependency model makes those extremes sufficient for the bounds, including shared dependencies. Unsupported cycles are not assumed available. A cycle without enough evidence to anchor availability remains unknown unless another constraint establishes its state. Missing references are rejected instead of being ignored. Callers can represent missing evidence as an explicit unknown node or mark the whole snapshot incomplete. In the latter case, the assessment does not claim any service definitely available.

`OperationalImpactEvaluator.Review` checks the numeric outage budget, protected services, and explicit preflight, rollback and approval facts. A definite violation is unsafe. A potentially binding constraint, incomplete topology, or unverified prerequisite remains unknown. A safe decision means only that the supplied inputs meet the modeled checks. The caller remains responsible for authorization, scope isolation, freshness, policy ownership and evidence verification. This slice does not load tenant data, perform approvals, register an HTTP route, or authorize remediation.

The offline .NET candidate uses the exact application source and answers the FND-123 v1 protocol. It uses only the input graph and proposed change, never the oracle or expected outcomes. The focused workflow runs it through the pinned adapter on all seven checked-in worlds, compares 32 additional generated cases with the independent enumeration oracle, and exercises malformed input, unresolved cycles and a removed cyclic dependency.

```sh
dotnet build scripts/assurance/fnd123-runtime/OperationalImpactRuntime.csproj -c Release
python scripts/ci/tests/verify_operational_impact_runtime.py \
  --dotnet "$(command -v dotnet)" \
  --assembly scripts/assurance/fnd123-runtime/bin/Release/net10.0/OperationalImpactRuntime.dll
```

## Remaining product integration

This is the bounded operational prediction and safety slice that the assurance adapter calls, not a completion of FND-117–122. Live graph discovery, evidence freshness and authorization, tenant policy and override provenance, portfolio optimization, and an authoritative release caller are separate work. No production changes, customer mutation, or release authorization are made here.

## Verified offline closeout

On 2026-12-03 the **offline synthetic assurance slice** was verified on [master revision `a253e199606f`](https://github.com/joefrancisGA/ArchLucid/commit/a253e199606f2458f2cd2b9e88bc25783f10b311). The original fixtures, oracle, runtime adapter, and negative controls remain unchanged. The replay used byte-verified source and configuration blobs from that revision, Python 3.12.16, and .NET SDK 10.0.100. The standalone Release build restored from an empty local package source and finished with zero warnings and errors.

| Focused check | Result |
| --- | --- |
| Assurance evaluator and calibration controls | 12 passed |
| Adapter framing, evidence binding, and fail-closed controls | 8 passed |
| Paired-engine comparison regressions | 13 passed |
| Compiled runtime via independent comparison | 4 passed, covering all seven retained worlds, 32 generated worlds, cycle handling, and malformed requests |
| Explicit pinned adapter replay under the actual Git revision | Seven predictions returned, zero missing cases, zero material regressions |

To reproduce, run the three Python suites and the compiled-runtime test in the [focused workflow at the verified revision](https://github.com/joefrancisGA/ArchLucid/blob/a253e199606f2458f2cd2b9e88bc25783f10b311/.github/workflows/fnd123-operational-impact-assurance.yml). Use the pinned adapter command above to capture a new prediction. The actual adapter run for this record pins the same executable launcher before and after the process. The manifest records the separately hashed assembly and sidecars rather than implying the launcher hash covers them.

The retained [prediction](evidence/fnd123/a253e199/prediction.json), [assurance report](evidence/fnd123/a253e199/report.json), and [verification manifest](evidence/fnd123/a253e199/manifest.json) preserve the raw replay, source identities, artifact hashes, and test counts. The standalone evaluator rechecked the saved prediction against the exact suite and reported the same outcome. There were 37 passing checks with zero failures or skips, in addition to that recheck.

**Still open (owner / release, not engineering):** use the opt-in check for an authorized candidate release and compare against authorized, comparable post-change observations when available. Local CLI tests cover signoff holds for missing, invalid, different-revision, incomplete and regressed pinned inputs. No such observations were supplied. Production calibration and drift are not measured, and `promotionAuthorized` remains `false`. The replay did not exercise live inventory, a mounted product workflow, or a production release. Track execution under **G-ASSURANCE-21** and [FND123 engineering closeout](FND123_ENGINEERING_CLOSEOUT.md).
