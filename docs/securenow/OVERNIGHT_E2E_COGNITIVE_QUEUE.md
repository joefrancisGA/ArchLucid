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
| 1 | EL-3d | `cursor/evidence-lab-sql-dismiss-577a` | Cloud VM (done) | PR #9839 — pack dismiss (**merged**) |
| 2 | SN-SELF-05 | `cursor/securenow-self-05-anchors-577a` | Cloud VM (done) | PR #9837 — four checklist `#` anchors + vitest |
| 3 | E2E-QQ-FILTER | `cursor/e2e-question-queue-filter-empty-577a` | Cloud VM (done) | PR #9849 stacked on #9836 — `@cw-question-queue-filter-empty` |
| 4 | EL-3b/3c | `cursor/evidence-lab-qq-sql-disposition-577a` | This run | PR #9828 SQL replay 3b/3c |
| — | QUEUE | `cursor/overnight-pipeline-queue-577a` | This run | PR #9835 backlog doc |
| 5 | SN-COG-04 | `cursor/sn-cog-04-question-empty-577a` | This run | PR #9836 (rebase e2e agent if duplicate) |
| 6 | SN-SELF-06–08 | — | — | **Already on trunk**; no PR (only #9837 adds SN-SELF-05 anchors) |
| 7 | SN-DV-05–06 | `cursor/sn-dv-stall-map-577a` | Timer dequeue | PR #9848 — SN-DV-06 (**merged**) |
| 8 | IDH ratchet | — | Timer dequeue | **Already on trunk** (owner-forest legibility mock in `infra-diagrams-layout.mock.spec.ts` + `ui-playwright-infra-diagrams-layout`); no PR |
| 12 | CW-QQ reload | `cursor/e2e-cw-question-queue-reload-577a` | Timer dequeue | PR #9864 — post-reload Open/Answered filter assertions (**merged**) |
| 9 | IDG ratchet | `cursor/inventory-diagram-graphviz-ratchet-577a` | Timer dequeue | PR #9873 — Graphviz fdp owner-shape (**merged**) |
| 10 | EL-3e | `cursor/evidence-lab-sql-expiry-577a` | Timer dequeue | PR #9881 — SQL answer expiry (**merged**) |
| 11 | EL-3f | `cursor/evidence-lab-sql-multi-snapshot-577a` | Timer dequeue | PR #9898 — multi-snapshot negative scope (**merged**) |
| 13 | COG-watch | — | Timer dequeue | **Superseded by #19** (`51c4509d5c`) |
| 14 | A11y slice | `cursor/e2e-a11y-securenow-home-577a` | Timer dequeue | PR #9899 — SecureNow home mock axe (**merged**) |
| 15 | Frames | `cursor/inventory-diagram-frames-ratchet-577a` | Timer dequeue | PR #9900 — IDF-07 RG frame ratchet (**merged**) |
| 16 | EL-3g | `cursor/evidence-lab-sql-snapshot-counts-577a` | Timer dequeue | PR #9915 — multi-snapshot dismiss question counts (**open**) |
| 17 | EL-3h | `cursor/evidence-lab-sql-multi-subscription-577a` | Timer dequeue | PR #9930 — multi-subscription pack isolation (**open**) |
| 18 | EL-3i | `cursor/evidence-lab-sql-same-package-577a` | Timer dequeue | PR #9940 — identical package byte replay queues (**open**) |
| 19 | COG-watch | — | Timer dequeue | **Trunk OK** (`51c4509d5c`) — `check_securenow_cognitive_load.py` + unittest pass; no PR |
| 20 | A11y slice | `cursor/e2e-a11y-securenow-first-hour-577a` | Timer dequeue | PR #9945 — SecureNow first-hour mock axe (**open**) |
| 21 | A11y slice | `cursor/e2e-a11y-securenow-self-service-577a` | Timer dequeue | PR #9948 — SecureNow self-service mock axe (**open**) |
| 22 | A11y slice | `cursor/e2e-a11y-securenow-pilot-decision-577a` | Timer dequeue | PR #9952 — SecureNow pilot-decision mock axe (**open**) |
| 23 | A11y slice | `cursor/e2e-a11y-securenow-compliance-notes-577a` | Timer dequeue | PR #9955 — SecureNow compliance-notes mock axe |

## Queued (dequeue in order)

| # | ID | Prompt / source | Branch slug | Notes |
| --- | --- | --- | --- | --- |
| 24 | SN-COG-05 | Remediation waves empty copy e2e | `sn-cog-05-waves-empty-577a` | Mock workbench `@sn-cog-05-waves-empty` |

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

# Infra diagrams layout (mock)
cd archlucid-ui && MOCK_E2E_SKIP_NEXT_BUILD=1 MOCK_E2E_OPERATOR_PORT=3002 \
  npx playwright test -c playwright.operator-mock.config.ts --project=chromium-infra-diagrams-layout

# SQL evidence lab
export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.Persistence.Tests/ArchLucid.Persistence.Tests.csproj \
  --filter 'FullyQualifiedName~SecureNowSqlOfflineQuestionReplayTests'
```