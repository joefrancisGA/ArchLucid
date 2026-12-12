> **Scope:** Engineering snapshot of recurring **FND-061 Evidence Authorization** PR check failures and compile-first trends — for agents and release triage, not buyer assurance. Regenerate after heavy merge windows; counts are point-in-time.

# FND-061 PR check failure digest

**Captured window:** 2026-12-10 UTC (FND-061 runs since 2026-12-08 + trunk CI hygiene incident through **#10539**).

**How to refresh (approximate):**

```bash
gh run list --workflow "FND-061 Evidence Authorization" --created YYYY-MM-DD --limit 150 \
  --json conclusion,databaseId,createdAt,displayTitle
# For failures: gh run view <id> --log-failed | rg 'error CS'
```

Also compare **CI** and **FND-011** on the same SHA when FND-061 is red — many are **cascade compile** failures, not authorization regressions.

---

## Outcome counts (80-run sample, FND-061 since 2026-12-08 UTC)

| Conclusion | Count |
|------------|------:|
| success | 39 |
| cancelled | 36 |
| failure | 5 |

**Interpretation:** Completed FND-061 failures remain a small fraction; **cancelled** dominates during heavy merge windows (runner / concurrency churn).

**Completed success rate (non-cancelled):** ~**89%** (39 / 44).

---

## Trunk CI cascade (2026-12-09 – 2026-12-10) — not FND-061 regressions

| Signature | Where it failed | Mitigation (shipped **#10539**) |
|-----------|-----------------|----------------------------------|
| Merge conflict markers in `OVERNIGHT_E2E_COGNITIVE_QUEUE.md` | `CI: beta-readiness wiring guards`, `CI: guards pre-corset (text)` | Resolve markers on trunk; never merge conflict tails |
| `check_workflow_pull_request_branches` | Same beta-readiness bundle | Satellite FND workflows → **`workflow_dispatch` only** |
| `check_direct_clock_access` on FND-162 receipt runner | Beta-readiness | `TimeProvider.System.GetUtcNow()` in assurance harness |
| Gitleaks on test/terraform fixtures | `Security: gitleaks` (push corset) | Targeted `.gitleaks.toml` allowlists |
| **`CS0246` `ITenantArtifactBytesStore`** on stale PR tips | PR `.NET: fast core — build` | Rebase onto green `master`; not missing on trunk |
| Push corset **cancelled** | `UI typecheck on push` | Witness churn; use latest non-cancelled run on `master` |

**Follow-up (path lanes):** FND-167 / FND-195 / FND-199 / FND-236–240 proofs run from **`ci.yml`** when `detect_ci_path_lanes.py` matches the former standalone workflow path filters (see `docs/engineering/GITHUB_ACTIONS_HYGIENE.md`).

Refresh open PRs onto `master` after trunk fixes:

```bash
bash scripts/ci/refresh_open_pr_heads_with_master.sh
```

---

## Error signature frequency (historical, 2026-12-07 sample)

| Signature | Approx. hits | Likely cause |
|-----------|-------------:|--------------|
| **CS7036** `OperationalSecurityFindingIngestService` missing **`logger`** | 44 | Stale PR tips; use `OperationalSecurityFindingIngestTestFactory` |
| **CS7036** `BackgroundJobWorkUnitExecutor` missing **`workUnitScopeResolver`** | 3 | Same arity-drift class |
| **CS1503 / CS1912 / CS0104 / CS0579** (Dec 6–7 AM) | historical | Parallel trust-spine churn; DI / alias guards on trunk |

---

## Systemic remediations (2026-12-07, still current)

| Trend | Mitigation |
|-------|------------|
| **CS7036 ingest `logger`** | Optional logger with `NullLogger` fallback; `OperationalSecurityFindingIngestTestFactory` in `ArchLucid.TestSupport` |
| **CS7036 background job scope resolver** | Optional last ctor arg with fail-closed stand-in |
| **CS0104** canonical port migration | DI service-key guard; canonical type aliases in tests |
| **CS0579 / parallel-agent hygiene** | Run `AuthorizationTests.proj` before large merge batches |
| **CS0246** xUnit in new tests | `global using Xunit` in test `GlobalUsings.cs` |
| **Cancelled / queued** | Runner backlog and merge churn — not product regressions |

---

## Monitoring heuristics

- After heavy merge nights, re-sample FND-061 if **success / (success + failure)** on **completed** (non-cancelled) runs drops below ~**80%**.
- Treat **FND-011** red on a PR as **compile cascade** until FND-061 compile is green on that commit.
- Before push, agents should run `bash scripts/ci/run_beta_readiness_wiring_guards.sh` (see `docs/engineering/AGENTS.md`).
- **`master` push corset** does not run **.NET push corset** (RC branches only) — use **PR CI**, **FND-061**, or RC dispatch for Release compile evidence on trunk.
- Prefer **`OperationalSecurityFindingIngestTestFactory.Create`** over hand-written `new OperationalSecurityFindingIngestService(...)` when adding SecureNow / infra-evidence tests.