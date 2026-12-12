> **Scope:** Decision record for **FND-239** — what Cursor and related coding agents can change in this repository and whether each power is intended. Internal engineering only. Does not change merge authority, branch protection, or agent rules.

**Recorded:** 2026-12-12. **Branch protection API:** not readable from this automation host (403); settings below are from repository instructions and script behavior, not a live export.

# FND-239 — Coding-agent delivery controls

## Question

What can a coding agent do to this repository without a human, and is each power intended?

## Entry points

| Entry point | Typical powers | Intended control |
| --- | --- | --- |
| **Cursor Cloud Agent** (this workflow) | Read repo; edit files; run scoped shell; `git push`; open/update PRs via the managed PR tool; must not merge PRs unless the user explicitly asks | Workspace rules: no merge; `ManagePullRequest` only for PR create/update; branch naming `cursor/*-1877`; scoped compile/test budgets in `AGENTS.md` |
| **Cursor IDE Agent** | Same class of tools in the developer checkout | `.cursor/hooks.json` blocks `Write` / `StrReplace` on paths dirty at session start; `check-working-tree-path.ps1` before edits |
| **Slash `/al-merge`** | Batch-merge open PRs via `scripts/agent/al-merge-open-prs.ps1` | Human-invoked only; default `--admin` documented in script header; not available to Cloud Agent without explicit user instruction |
| **Task subagents** | Delegated search, debug, computer-use | Model allowlist rule; no automatic merge or production deploy |
| **Delegated API agents** (`/al-api`, `/al-bug-api`) | Launch cloud workers on authorized repos | Model allowlist; separate branch naming; RequestAccess for foreign repos |

## Credentials and connections

| Asset | Cloud Agent VM | Notes |
| --- | --- | --- |
| Git remote push | Yes, lease token for granted repos | Push does not bypass required CI on `master` |
| GitHub `gh` CLI | Read-oriented for this agent policy | PR open/update uses `ManagePullRequest`, not `gh pr create` |
| MCP namespaces | As configured on the run (Azure, GitHub, Linear, …) | Use only when task-relevant; no preemptive auth |
| Production Azure / customer tenants | No write path in product code (SA-22 hold) | Agents do not receive Owner roles on customer subscriptions |

## Pull request and merge

| Action | Allowed for Cloud Agent? | Control |
| --- | --- | --- |
| Commit on feature branch | Yes | User or cloud task directs branch |
| Push branch | Yes | CI runs on push |
| Create or update PR | Yes | `ManagePullRequest`; ready for review by default |
| Merge PR | **No** unless user explicitly instructs | Standing rule in agent instructions |
| Force-push | Only with lease on owned PR branch | Documented git policy |

**Gap:** Classic branch-protection JSON (`gh api repos/{owner}/{repo}/branches/master/protection`) returned **403** for the Cloud Agent credential on 2026-12-12. A redacted **rulesets** summary is checked in at [`assurance/GITHUB_REPO_RULESETS_SNAPSHOT.json`](../assurance/GITHUB_REPO_RULESETS_SNAPSHOT.json) (names, enforcement, rule types only). Operators may still attach required-check and reviewer detail from a session with admin read access.

## Unintended powers — follow-up

| Observation | Backlog |
| --- | --- |
| `/al-merge` with `-Admin` can bypass failing checks when an operator runs it | No row; operator-only; document in runbooks (existing script comment) |
| Cloud Agent can push directly to a long-lived branch without a PR if misconfigured | Prevented by task policy (push then PR); no new executable gate in **FND-239** |

## Decision

**FND-239** closes at decision-record scope. Intended controls are procedural (rules, hooks, merge script invocation). No new executable enforcement ships under this row. Revisit when branch protection or Cloud Agent PR defaults change materially.