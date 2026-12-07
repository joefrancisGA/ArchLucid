# Overnight E2E + cognitive-load work queue

**Purpose:** Serialized backlog for Cloud Agents, path-scoped Playwright, and `check_securenow_cognitive_load.py`. Not full `ci.yml`. Owner walks (M-311, M-315, etc.) stay out of scope.

**Rules**

- One row → one branch `cursor/<slug>-577a` → one PR to `master`.
- Verification: path-scoped jobs only (`ui-playwright-infra-diagrams-layout`, vitest, scoped `dotnet test`, cognitive-load Python script).
- Skipped SQL or skipped Playwright is not done.
- After push: subscribe this run to `subscribe_github_ci` for the head branch.

## Active (in flight)

| # | ID | Branch | Agent / owner | Acceptance |
| --- | --- | --- | --- | --- |
| 27 | SN-LIFT-13 | `cursor/sn-lift-13-diagram-question-next-577a` | Follow-up dequeue | `securenow-score-lift-13-diagram-question-next.md` |

## Completed (merged / trunk)

| # | ID | PR / note |
| --- | --- | --- |
| 1–24 | Overnight EL / E2E / COG slices | See prior timer merges (#9828–#9959, #9962) |
| 25 | SN-LIFT-05 | #9964 (**merged**) |
| 26 | SN-LIFT-06 | **Trunk** — `check_securenow_accessibility.py` + unit tests |
| — | SN-LIFT-07–12 | **Trunk** — score-lift copy/checker batches already shipped |

## Queued (dequeue in order)

| # | ID | Prompt / source | Branch slug | Notes |
| --- | --- | --- | --- | --- |
| 28 | SN-LIFT-14 | `securenow-score-lift-14-collection-stuck-link.md` | `sn-lift-14-collection-stuck-link-577a` | Customer self-sufficiency |
| 29 | EL-next | `EVIDENCE_LAB_SQL_QUESTION_REPLAY.md` — coordinator graph slice | `evidence-lab-sql-coordinator-577a` | Owner-sized; not dequeue without authorization |
| 30 | SN-COG-06 | `securenow-cognitive-load-06-checker.md` | — | **Trunk** (checker + unittest); skip |

## Dequeue prompt (paste to Cloud Agent / timer)

```text
Continue OVERNIGHT_E2E_COGNITIVE_QUEUE.md in joefrancisGA/ArchLucid.
1. Read docs/securenow/OVERNIGHT_E2E_COGNITIVE_QUEUE.md and AGENTS.md (Cloud/Linux).
2. Skip any row already merged to master or with an open PR in Active.
3. Take the lowest # Queued row; create branch cursor/<slug>-577a from origin/master.
4. Implement exactly the cited prompt file; path-scoped tests only; no full master CI.
5. Commit, git push -u origin <branch>, create/update PR to master.
6. Edit OVERNIGHT_E2E_COGNITIVE_QUEUE.md: move row to Active with branch name.
7. Reply with PR URL, verification commands run, and the next queued #.
```

## Local commands (reference)

```bash
python3 scripts/ci/check_securenow_cognitive_load.py
python3 scripts/ci/check_securenow_accessibility.py

cd archlucid-ui && MOCK_E2E_SKIP_NEXT_BUILD=1 MOCK_E2E_OPERATOR_PORT=3002 \
  npx playwright test -c playwright.operator-mock.config.ts --project=chromium-infra-diagrams-layout

export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.Persistence.Tests/ArchLucid.Persistence.Tests.csproj \
  --filter 'FullyQualifiedName~SecureNowSqlOfflineQuestionReplayTests'
```