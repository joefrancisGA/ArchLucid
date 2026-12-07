> **Scope:** Engineering snapshot of recurring **FND-061 Evidence Authorization** PR check failures and compile-first trends — for agents and release triage, not buyer assurance. Regenerate after heavy merge windows; counts are point-in-time.

# FND-061 PR check failure digest

**Captured window:** 2026-12-07 UTC (~18:00–23:00 UTC sample of 25 failed runs + prior Dec 6–7 digest).

**How to refresh (approximate):**

```bash
gh run list --workflow "FND-061 Evidence Authorization" --created YYYY-MM-DD --limit 150 \
  --json conclusion,databaseId,createdAt,displayTitle
# For failures: gh run view <id> --log-failed | rg 'error CS'
```

Also compare **CI** and **FND-011** on the same SHA when FND-061 is red — many are **cascade compile** failures, not authorization regressions.

---

## Outcome counts (recent 80-run sample, 2026-12-07 evening UTC)

| Conclusion | Count |
|------------|------:|
| queued / pending | 44 |
| cancelled | 21 |
| failure | 10 |
| success | 5 |

**Interpretation:** Completed failures in this window were almost entirely **`AuthorizationTests.proj` Release compile** cascades (`scripts/ci/AuthorizationTests.proj`), not authorization test regressions.

---

## Error signature frequency (25 failed runs sampled 2026-12-07)

| Signature | Approx. hits | Likely cause |
|-----------|-------------:|--------------|
| **CS7036** `OperationalSecurityFindingIngestService` missing **`logger`** | 44 | Required logger ctor arg landed on Application while stale PR tips still `new` without it (`SecureNowSqlPrivilegeEngineReplayTests`, `SecureNowFullCoordinatorSqlReplayTests`) |
| **CS7036** `BackgroundJobWorkUnitExecutor` missing **`workUnitScopeResolver`** | 3 | Same arity-drift class; `CreateSut` on master already passes `Mock.Of<IBackgroundJobWorkUnitScopeResolver>()` |
| **CS1503 / CS1912 / CS0104 / CS0579** (prior Dec 6–7 AM window) | historical | Parallel trust-spine / governance churn; see prior mitigations below |

---

## Systemic remediations (2026-12-07)

| Trend | Mitigation |
|-------|------------|
| **CS7036 ingest `logger`** | Optional logger with `NullLogger` fallback on `OperationalSecurityFindingIngestService`; shared `OperationalSecurityFindingIngestTestFactory` in `ArchLucid.TestSupport`; regressions lock omitted-logger construction |
| **CS7036 background job scope resolver** | Optional last ctor arg with fail-closed missing-resolver stand-in; regression asserts `ExecuteAsync` throws when omitted |
| **CS0104** canonical port migration | #9811 DI service-key guard; #9812/#9819 alias fixes; #9994 ambiguous bare `IFindingsOrchestrator` guard when `Api.Tests` imports `Core.Persistence.Ports` without canonical type alias |
| **CS0579 / CS0105 / CS1912** parallel-agent hygiene | Short-lived on feature branches; run `AuthorizationTests.proj` before large merge batches |
| **CS0246** xUnit in new tests | `ArchLucid.Integrations.AzureExtractor.Tests/GlobalUsings.cs` (`global using Xunit`) |
| **Cancelled / queued** push corset | Runner backlog and `master` merge churn — not product regressions |

---

## Monitoring heuristics

- After heavy merge nights, re-sample FND-061 if **success / (success + failure)** on **completed** (non-cancelled) runs drops below ~**80%**.
- Treat **FND-011** red on a PR as **compile cascade** until FND-061 compile is green on that commit.
- **`master` push corset** (`UI typecheck on push`) does not run **.NET push corset** (RC branches only) — use **PR CI**, **FND-061**, or **RC tip crockpot** for Release compile evidence on trunk.
- Prefer **`OperationalSecurityFindingIngestTestFactory.Create`** over hand-written `new OperationalSecurityFindingIngestService(...)` when adding SecureNow / infra-evidence tests.
