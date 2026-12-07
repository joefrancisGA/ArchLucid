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
| 25 | SN-LIFT-05 | `cursor/sn-lift-05-a11y-scope-577a` | Timer dequeue | `securenow-score-lift-05-a11y-scope-pages.md` — operator notes in a11y scope |

## Completed (merged / trunk)

| # | ID | PR / note |
| --- | --- | --- |
| 1 | EL-3d | #9839 (**merged**) |
| 2 | SN-SELF-05 | #9837 (**merged**) |
| 3 | E2E-QQ-FILTER | #9849 (**merged**) |
| 4 | EL-3b/3c | #9828 (**merged**) |
| 5 | SN-COG-04 | #9836 (**merged**) |
| 6 | SN-SELF-06–08 | **Trunk** |
| 7 | SN-DV-05–06 | #9848 (**merged**) |
| 8 | IDH ratchet | **Trunk** |
| 9 | IDG ratchet | #9873 (**merged**) |
| 10 | EL-3e | #9881 (**merged**) |
| 11 | EL-3f | #9898 (**merged**) |
| 12 | CW-QQ reload | #9864 (**merged**) |
| 13–19 | COG-watch | **Trunk** (`check_securenow_cognitive_load.py` + SN-COG-06 checker) |
| 14 | A11y home | #9899 (**merged**) |
| 15 | Frames | #9900 (**merged**) |
| 16 | EL-3g | #9915 / CI fix #9962 (**merged**) |
| 17 | EL-3h | #9930 (**merged**) |
| 18 | EL-3i | #9940 (**merged**) |
| 20 | A11y first-hour | #9945 (**merged**) |
| 21 | A11y self-service | #9948 (**merged**) |
| 22 | A11y pilot-decision | #9952 (**merged**) |
| 23 | A11y compliance-notes | #9955 (**merged**) |
| 24 | SN-COG-05 | #9959 (**merged**) |

## Queued (dequeue in order)

| # | ID | Prompt / source | Branch slug | Notes |
| --- | --- | --- | --- | --- |
| 26 | SN-LIFT-06 | `securenow-score-lift-06-a11y-checker.md` | `sn-lift-06-a11y-checker-577a` | After #25 |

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
# Cognitive load contract
python3 scripts/ci/check_securenow_cognitive_load.py

# Accessibility scope contract
python3 scripts/ci/check_securenow_accessibility.py

# Infra diagrams layout (mock)
cd archlucid-ui && MOCK_E2E_SKIP_NEXT_BUILD=1 MOCK_E2E_OPERATOR_PORT=3002 \
  npx playwright test -c playwright.operator-mock.config.ts --project=chromium-infra-diagrams-layout

# SQL evidence lab
export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.Persistence.Tests/ArchLucid.Persistence.Tests.csproj \
  --filter 'FullyQualifiedName~SecureNowSqlOfflineQuestionReplayTests'
```