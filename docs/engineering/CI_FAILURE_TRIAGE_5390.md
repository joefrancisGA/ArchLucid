# CI failure triage — security PRs and protected master (#5390)

## Immediate policy

1. Review failing job logs for security-sensitive PRs (including historical #5385–#5388 class).
2. Classify each failure line with `scripts/ci/classify_ci_check_failures.py` (**infrastructure** vs **code_or_test**).
3. Fix root cause; **rerun** checks. Do **not** auto-merge failing PRs.
4. Merge only when live GitHub **required status checks** are green (see `.github/BRANCH_PROTECTION.md`).

## Infrastructure vs code (heuristics)

| Signal | Likely class |
|--------|----------------|
| Runner disk, timeout, 502/503, artifact download | infrastructure |
| `Assert.`, `error CS`, test project failures, lint | code_or_test |
| Unknown | Manual review — treat as **BLOCKED** for merge |

## Ruleset / master protection

Repository administrators must confirm rulesets in GitHub (cannot be applied from files alone). Intended required contexts: `.github/rulesets/golden-cohort-gate-required-check.json` (five contexts). Security-specific gates remain additive and are tracked separately from SecureNow beta evidence (#5367).

## Recorded outcome template

| PR | Failing check | Class | Fix | Rerun URL | Merge? |
|----|---------------|-------|-----|-----------|--------|
| (example) | `.NET: fast core` | code_or_test | (commit) | (URL) | Only if green |
