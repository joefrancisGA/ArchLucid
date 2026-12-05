# Test Aspects E2E

Baseline recorded December 5, 2026. This is a ledger of named journey evidence, not certification of a release candidate or a count of individual tests.

| Critical journey | Status and latest evidence on record | Proof still needed |
| --- | --- | --- |
| First sign-in and workspace access | **Partial.** The nightly Chromium case established a fresh signed-in BFF session and confirmed scoped tenant access using a synthetic JWT and SQL at [`26f05952`][nightly-revision]. | A real configured identity-provider round trip for a scoped preview user, including return to the original review deep link. |
| ArchLucid intake → seal → export | **Partial.** Normal draft intake and publication produced the exact seal. The Working review blocked ZIP download, displayed the Career coverage reason beside the control, and persisted no successful export in the local Chromium/SQL case at [`8656c735`][zip-copy-revision]. The earlier full first-session Word branches stopped before export at [`26f05952`][nightly-revision]. | A genuinely eligible review and browser ZIP download that matches the approved seal, rejects the wrong-review control, and records one successful audit event. Keep a separately tracked full first-session Word proof. |
| SecureNow inventory → findings → diagram | **Verified for synthetic capture.** Complete inventory was reverified on December 5 in disposable Chromium/SQL at [`fd97fcf0`][securenow-02-revision]. The partial case retains its December 3 evidence at [`26f05952`][nightly-revision]. The cases bind the findings and diagram to the selected capture and check a real Mermaid download. The partial case also checks how the UI qualifies incomplete evidence. [Named Chromium job][nightly] | Confirm preview Free grants with a real scoped synthetic snapshot before making a Free deployment claim. |
| Approval → audit | **Verified for approval.** A distinct reviewer approved in Chromium, the exact request stayed approved after reload, and one durable audit row matched the review, approval, and reviewer in disposable SQL. Evidence from the targeted approval regression at the [Worker and ZIP fixture change][worker-revision]. | Rejection and self-approval have separate coverage. This result does not certify those variants. |
| Failed review → retry → recovery | **Failed for user-initiated retry.** Chromium opened a genuinely failed review and confirmed Re-run. The server accepted the retry for the same review, then raised `NoScheduledAgentTasksException` without publishing a seal. [Targeted retry case][retry-03-revision]. The separate [automatic Worker recovery case][worker-revision] still has a pass. | Resume the interrupted Authority work for the same review rather than entering the missing agent-task loop, then verify one completed graph and one seal. |

**Baseline score:** 2 of 5 journeys verified in their stated scopes, on mixed revisions. Two are partial and one has a reproduced failure. The positive ArchLucid ZIP variant remains fixture-blocked. It is neither a pass nor an observed regression in the download path. These counts are not a statement about the current RC.

## One iteration at a time

1. Choose a named journey and one observable outcome. Rotate ArchLucid and SecureNow where practical, and include the shared identity and governance lanes. Prefer a gap or evidence that predates the candidate being evaluated.
2. Select one existing case with an exact filter. Run on a fresh disposable SQL/API/Chromium stack for local proof. If release CI is required, use the authorized RC branch. Do not trigger full master CI for a routine iteration.
3. Record revision, environment, test name, actual result and remaining gap. Label failures by the first verified boundary. Distinguish fixture blockers, skips and regressions. Record a journey as verified only for the stated scope and completed outcome. A mock, inferred result, or successful setup is not a substitute for the intended outcome.

## Iteration 01 · ArchLucid sealed ZIP denial · December 5

- **Test:** `python3 scripts/ci/run_governance_approval_audit_e2e.py --case export-denied` · one targeted case on a disposable loopback SQL Server, Release API and Chromium.
- **Result:** **Pass** at [`8656c735`][zip-copy-revision] for the UI and case change, using the existing local Release API. The real browser displayed “This review is sealed” and the server's Career reason beside the disabled ZIP control, with no ZIP finalize hint. The same scoped session received the specific 409 without an attachment, no browser download occurred, and no successful `RunExported` event was persisted.
- **Coverage:** the denial case advanced. The full intake-to-successful-ZIP journey remains **partial**. The last positive preflight used real draft intake to seal both reviews but returned 1 measured engine against the 47-engine floor. No gate or eligibility rules changed.
- **Next rotation:** SecureNow complete capture. In the [disposable first-session setup](CORE_PILOT_FIRST_SESSION_ACCEPTANCE.md#signed-in-browser-regression), select `SecureNow: signed in.*complete evidence` from `live-api-first-signed-in-session.spec.ts` with one worker and zero retries.

## Iteration 02 · SecureNow complete inventory · December 5

- **Test:** `live-api-first-signed-in-session.spec.ts --grep 'SecureNow: signed in.*complete evidence' --workers=1 --retries=0`. Fresh isolated catalog and synthetic Azure ZIP, local Release API with durable recovery and dependency-aware analysis enabled, and real Chromium. One named case executed. The focused route build used the existing local API binary. This is not deployed RC or external identity-provider evidence.
- **Result:** **Pass** in 12.1 seconds at [`fd97fcf0`][securenow-02-revision] for the spec. All six stages completed in order. The scoped session was established, the report identified the exact capture and covered its synthetic storage resource, findings were visible, the diagram rendered as SVG, and the downloaded `.mmd` contained Mermaid syntax and an expected inventory label. The capture-to-analysis phase took 8.0 seconds in this run.
- **Harness fix:** Bootstrap the scoped local session from the same-origin health page. The first replay stopped during sign-in navigation after creating the cookie. The new setup still checks the real HttpOnly cookie and authenticated tenant; no path, findings, diagram, or download assertion was weakened. The partial variants were not rerun.
- **Next suggested rotation:** ArchLucid user-initiated Retry. The automatic Worker restart is already covered. The next missing proof is clicking the product's Retry control and completing the same review with no duplicate work or seal.

## Iteration 03 · ArchLucid user-initiated retry · December 5

- **Test:** `python3 scripts/ci/run_governance_approval_audit_e2e.py --case retry` at [`971874fc`][retry-03-revision]. One scoped Chromium scenario, a fresh SQL catalog, the local Release API and a real Worker in Simulator mode.
- **Setup and admission passed.** The browser submitted one review. The Worker persisted intake, then encountered the isolated graph-stage fault. The outbox recorded the failure and the original review showed its recovery action. After removing the fault, the browser opened and confirmed Re-run. The endpoint returned HTTP 202 for the original review's operation.
- **Recovery failed twice.** The API entered the agent task execution path and raised `NoScheduledAgentTasksException` because the original Authority work had not reached task scheduling. The second run confirmed in SQL that the original review had a context snapshot, one retry and one retry audit, but zero graphs and zero seals. The deferred-resume predicate excludes runs that already have a context snapshot, even if the Authority work stopped before publishing a graph or scheduling tasks. The opt-in test remains red, and its same-review checkpoint, graph, seal and retry audit assertions remain in place.
- **Next action:** Correct the transition for retries of interrupted pre-task Authority work without bypassing scope, evidence binding, or seal rules. Re-run this single case for proof. No product code, CI path, or release gate changed in this iteration.

[nightly]: https://github.com/joefrancisGA/ArchLucid/actions/runs/47029884576/job/143991840640
[nightly-revision]: https://github.com/joefrancisGA/ArchLucid/commit/26f05952b3818d853b55f69259744939d5a501e9
[worker-revision]: https://github.com/joefrancisGA/ArchLucid/commit/e48c8394cc6bb708b63877778fb626ac061f5bab
[zip-copy-revision]: https://github.com/joefrancisGA/ArchLucid/commit/8656c7354f6e1dd9fd53cbc464b74431a71648bd
[securenow-02-revision]: https://github.com/joefrancisGA/ArchLucid/commit/fd97fcf0414c10cfd66e6b4a93536aaedec9a83a
[retry-03-revision]: https://github.com/joefrancisGA/ArchLucid/commit/971874fce8be80762a4df20fba9f50ce5054947b
