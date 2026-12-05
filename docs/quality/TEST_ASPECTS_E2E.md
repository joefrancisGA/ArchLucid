# Test Aspects E2E

Baseline recorded December 5, 2026. This is a ledger of named journey evidence, not certification of a release candidate or a count of individual tests.

| Critical journey | Status and latest evidence on record | Proof still needed |
| --- | --- | --- |
| First sign-in and workspace access | **Partial.** The nightly Chromium case established a fresh signed-in BFF session and confirmed scoped tenant access using a synthetic JWT and SQL at [`26f05952`][nightly-revision]. | A real configured identity-provider round trip for a scoped preview user, including return to the original review deep link. |
| ArchLucid intake → seal → export | **Partial.** Normal draft intake and publication produced the exact seal. The Working review blocked ZIP download, displayed the Career coverage reason beside the control, and persisted no successful export in the local Chromium/SQL case at [`8656c735`][zip-copy-revision]. The earlier full first-session Word branches stopped before export at [`26f05952`][nightly-revision]. | A genuinely eligible review and browser ZIP download that matches the approved seal, rejects the wrong-review control, and records one successful audit event. Keep a separately tracked full first-session Word proof. |
| SecureNow inventory → findings → diagram | **Verified for synthetic capture.** The complete and partial inventory cases passed on December 3 at [`26f05952`][nightly-revision]. The cases bind the findings and diagram to the selected capture, exercise partial-evidence qualifications and check the Mermaid download. [Named Chromium job][nightly] | Refresh on the intended revision. Confirm preview Free grants with a real scoped synthetic snapshot before making a Free deployment claim. |
| Approval → audit | **Verified for approval.** A distinct reviewer approved in Chromium, the exact request stayed approved after reload, and one durable audit row matched the review, approval, and reviewer in disposable SQL. Evidence from the targeted approval regression at the [Worker and ZIP fixture change][worker-revision]. | Rejection and self-approval have separate coverage. This result does not certify those variants. |
| Failed review → retry → recovery | **Partial.** Real replacement Worker recovered the original delivery and preserved one graph. Chromium reloaded the same review, showed both expected graph nodes and no stale in-progress status, and did not submit a second review. Evidence from the [Worker recovery change][worker-revision]. | Trigger a retryable user-visible failure, use the actual Retry control, and prove same-review completion with no duplicate work or seal. Automatic Worker recovery does not substitute for that case. |

**Baseline score:** 2 of 5 journeys verified in their stated scopes, on mixed revisions. Three journeys have useful partial proof. The positive ArchLucid ZIP variant remains fixture-blocked. It is neither a pass nor an observed regression in the download path. These counts are not a statement about the current RC.

## One iteration at a time

1. Choose a named journey and one observable outcome. Rotate ArchLucid and SecureNow where practical, and include the shared identity and governance lanes. Prefer a gap or evidence that predates the candidate being evaluated.
2. Select one existing case with an exact filter. Run on a fresh disposable SQL/API/Chromium stack for local proof. If release CI is required, use the authorized RC branch. Do not trigger full master CI for a routine iteration.
3. Record revision, environment, test name, actual result and remaining gap. Label failures by the first verified boundary. Distinguish fixture blockers, skips and regressions. Record a journey as verified only for the stated scope and completed outcome. A mock, inferred result, or successful setup is not a substitute for the intended outcome.

## Iteration 01 · ArchLucid sealed ZIP denial · December 5

- **Test:** `python3 scripts/ci/run_governance_approval_audit_e2e.py --case export-denied` · one targeted case on a disposable loopback SQL Server, Release API and Chromium.
- **Result:** **Pass** at [`8656c735`][zip-copy-revision] for the UI and case change, using the existing local Release API. The real browser displayed “This review is sealed” and the server's Career reason beside the disabled ZIP control, with no ZIP finalize hint. The same scoped session received the specific 409 without an attachment, no browser download occurred, and no successful `RunExported` event was persisted.
- **Coverage:** the denial case advanced. The full intake-to-successful-ZIP journey remains **partial**. The last positive preflight used real draft intake to seal both reviews but returned 1 measured engine against the 47-engine floor. No gate or eligibility rules changed.
- **Next rotation:** SecureNow complete capture. In the [disposable first-session setup](CORE_PILOT_FIRST_SESSION_ACCEPTANCE.md#signed-in-browser-regression), select `SecureNow: signed in.*complete evidence` from `live-api-first-signed-in-session.spec.ts` with one worker and zero retries.

[nightly]: https://github.com/joefrancisGA/ArchLucid/actions/runs/47029884576/job/143991840640
[nightly-revision]: https://github.com/joefrancisGA/ArchLucid/commit/26f05952b3818d853b55f69259744939d5a501e9
[worker-revision]: https://github.com/joefrancisGA/ArchLucid/commit/e48c8394cc6bb708b63877778fb626ac061f5bab
[zip-copy-revision]: https://github.com/joefrancisGA/ArchLucid/commit/8656c7354f6e1dd9fd53cbc464b74431a71648bd
