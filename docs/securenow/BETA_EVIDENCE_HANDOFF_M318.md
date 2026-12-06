# SecureNow M-318 — beta evidence handoff

Reviewed 2026-12-05 against [`35dbdfdc8d9d8c21ef2d6c9eda6ff684dbae2bd5`](https://github.com/joefrancisGA/ArchLucid/commit/35dbdfdc8d9d8c21ef2d6c9eda6ff684dbae2bd5). **Preparation only.** No beta candidate or rollback SHA has been selected. All 22 rows of the [canonical execution matrix](BETA_EVIDENCE_MATRIX.json) remain `UNKNOWN`. Beta stays `NO_GO`. The current source review, older build results, and a future staging witness are different kinds of evidence.

## Start here when a candidate is selected

1. Record the **selected candidate SHA** and **known-good rollback SHA** in the [GTM decision record](../go-to-market/GTM_BACKLOG.md#gtm-preview-and-beta-decisions). Reuse an existing result only if it records the exact tested SHA, actual test command and immutable observed result. Do not substitute a PR head for its tested merge commit, a green job title for its test output, or a fixture for staging.
2. First inspect or run the existing [focused non-deploying beta smoke](../../.github/workflows/securenow-beta-deployment-smoke.yml) on the exact candidate. Check the **Application, Core, and Architecture TRX**, `requirement-attribution.json` and `offline-gate.json`. Prioritize the boundary case in the historical notes below. Review the filters and per-test outcomes rather than assuming the workflow covers the whole matrix.
3. Fill gaps with the scoped commands below, grouping shared checks to avoid a second build/test run for the same facts. Fill the canonical matrix only where the full requirement is supported by verified `test_command`, `result_reference`, and `commit_sha`. Run its [existing validator](BETA_EVIDENCE_GATE.md#commands). Then use the [human staging witness checklist](BETA_WITNESS_CHECKLIST.md) and [controlled pilot approval](CONTROLLED_PILOT_OFFER.md) for the separate release decision.

## What the existing runs actually show

| Evidence | Observed | How to use it |
| --- | --- | --- |
| [Offline receipt 46338233390](https://github.com/joefrancisGA/ArchLucid/actions/runs/46338233390/artifacts/15340638662) on `787dbf5dc962f448641b84e03d7f9c16ccfe17f5` | Raw TRX: Application **38 passed**, Core **4 passed**, Architecture **1 passed / 1 failed**. Attribution found **27 distinct tests**, with observed passing candidates for **4** rows, a failed candidate shared by **2** rows, and no mapped observed result for the other **16** rows. The offline gate is **FAIL**. | Use the row mappings below to order the next exact-SHA checks. Do not reuse these outcomes as candidate results. |
| [Offline receipt 40813439989](https://github.com/joefrancisGA/ArchLucid/actions/runs/40813439989/artifacts/12872918062) on `72fe0aaa5663f0c784a98e157d0ad7500dbf0e88` and [receipt 40808108114](https://github.com/joefrancisGA/ArchLucid/actions/runs/40808108114/artifacts/12871717554) on `f257cbc85e28f55511141e16a48479f52c0b0abd` | Both offline gates **FAIL**. Neither artifact produced attributable test results. Their reports flag unavailable TRX and record zero observed distinct tests. | Missing evidence, not a test failure for every row and not a pass even when a status step looks green. |
| [SecureNow Free standalone operator-shell job](https://github.com/joefrancisGA/ArchLucid/actions/runs/47153113010/job/144419708785) | Mock browser checks passed. | Useful for UI preparation for G-QA-08. It does not close M-318 or replace a signed-in witness on the selected beta candidate. |

**First rerun:** `SecureNowProductBoundaryTests`. The failed historical test was `Authority_and_platform_types_must_not_depend_on_SecureNow_implementation`. Its TRX named `ArchLucid.Application.Analysis.SecureNowRecoverySession` as depending on the `SecureNowArchitect` implementation namespace. Treat that as a specific lead, not a reproduced failure on the current source or a defect fix. The same historical class was attributed to both FR-AP-02 and NFR-03. It does not establish live Reader permissions either way.

## Row-by-row candidate queue

For a .NET row, the compact command means `dotnet test <project>/<project>.csproj -c Release --filter FullyQualifiedName~<selector>`. `App`, `Core`, `Architecture`, `API`, and `Composition` denote `ArchLucid.Application.Tests`, `ArchLucid.Core.Tests`, `ArchLucid.Architecture.Tests`, `ArchLucid.Api.Tests`, and `ArchLucid.Host.Composition.Tests`. These are candidate checks, not demonstrations of entire requirements. “None” means no scoped result was observed for that row in the reviewed offline attribution, not that there are no tests elsewhere.

| Row | Ready-to-run candidate check | Historical signal | What remains for the selected candidate |
| --- | --- | --- | --- |
| FR-EV-01 | App · `AzureInventorySnapshot` | None | Confirm exact inventory scope and partial or failed collection behavior. Real consented Reader collection is a separate staging witness. |
| FR-EV-02 | Composition · `InfraEvidenceCompositionModuleTests` | None | Verify missing or failed companion evidence stays visible and does not invalidate legitimate base inventory. Composition alone is insufficient. |
| FR-EV-03 | Core · `SecurityEvidencePathGuardTests` | Four distinct passing guard candidates | Keep the Core TRX. Separately witness how an operator can see and trace the recorded evidence categories. Shares the Core check with NFR-02. |
| FR-AP-01 | App · `ToxicCombinationEngineTests` | None | Record the selected candidate's executed engine cases and any unobserved path families. One engine suite is not all path engines. |
| FR-AP-02 | Architecture · `SecureNowProductBoundaryTests` | One architecture test failed | Recheck the product dependency boundary first and retain the actual test outcome. |
| FR-AP-03 | App · `SeverityTableTests` | None | Confirm the run records the intended ranking cases and dimensions. Do not infer a scorecard from one engine output. |
| FR-AP-04 | App · `SecurityEvidencePathReportAssemblerTests` | None | Confirm cut points are advisory and retain scope and citation context. Add the operator witness where the report is shown. |
| FR-AP-05 | App · `SecureNowArchitectOutcomeMetricsCalculatorTests` | None | Verify the metric calculation and separately walk mounted path inspection back to a scoped source. |
| FR-DG-01 | App · `Diagram` | None | Check the run includes the intended diagram modes and mounted evidence qualifier behavior. A match to an unrelated diagram test is insufficient. |
| FR-DG-02 | `python3 scripts/ci/check_securenow_archlucid_leak_guard_wiring.py` | None | Wiring is a preflight only. Inspect the buyer-visible “may access” wording and its evidence limits. Shares the wiring check with FR-UI-01. |
| FR-DG-03 | API · `RuntimeSecurity` | None | Confirm the tested cases exercise the intended runtime overlay and its scope/freshness presentation, not only scheduling. |
| FR-RM-01 | App · `RemediationInstanceServiceTests` | One passing cross-scope approval candidate | Verify advisory-only behavior and preserve the distinct external attestation. The historical result only covers one scope check. |
| FR-RM-02 | App · `RemediationInstanceVerificationEvaluatorPathTests` plus the offline workflow’s property tests | Fifteen distinct passing path candidates | Retain later-snapshot and unavailable/partial evidence outcomes. Stage one authorized witness before claiming live verification. |
| FR-RM-03 | App · `SecurityAssetAssertion` | None | Observe expiry and scope boundaries for the selected candidate. |
| FR-UI-01 | `python3 scripts/ci/check_securenow_archlucid_leak_guard_wiring.py` | None | Confirm the tool is wired, then check the actual mounted SecureNow shell boundary. |
| FR-UI-02 | From `archlucid-ui`, `npm run test -- score-lift-round` | None | Identify the specific executed mounted terminology cases and inspect buyer-visible security language. |
| NFR-01 | API · `TenantIsolation` | None | Retain authorized staging witness results for both tenant and workspace denial. Fixture or architecture tests are not a live isolation result. |
| NFR-02 | Core · `SecurityEvidencePathGuardTests` | The same four passing Core candidates as FR-EV-03 | Reuse the candidate Core run, then witness the ordinal evidence wording as displayed. |
| NFR-03 | Architecture · `SecureNowProductBoundaryTests` | The same architecture failure as FR-AP-02 | Reuse the candidate Architecture run. Independently verify the authorized Azure Reader-only collection and permission boundary. |
| NFR-04 | [Scoped read-latency probe](../../scripts/ci/probe_securenow_cold_read.py) | None | Needs an authorized non-production target, operator-held credentials, and representative scoped workload. First-read timings alone are not proof of path computation scale. |
| NFR-05 | `dotnet test ArchLucid.Host.Composition.Tests/ArchLucid.Host.Composition.Tests.csproj -c Release` | None | Identify the executed single-platform composition/catalog assertions and retain explicit evidence for the requirement. Suite-level success alone does not identify them. |
| NFR-06 | `python3 scripts/ci/check_securenow_accessibility.py` | None | Use the source check as preparation and retain the targeted UI accessibility and manual keyboard/operator evidence. |

## What still needs an owner or authorized operator

- Pick and record the immutable candidate and rollback revisions, then authorize the isolated staging scope.
- Witness consented, read-only Azure collection, mounted provenance and advisory behavior, and an attested later-snapshot verification. Confirm tenant/workspace isolation in the approved staging environment. None of the offline receipts establishes those facts.
- Witness rollback and preserved sealed evidence under **G-OPS-04**, then record support, privacy and sponsor clearance and the explicit owner release decision.

No candidate was selected, no live checks were run, no scope was provisioned, and no full master CI was dispatched for this handoff.
