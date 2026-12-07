> **Scope:** Engineering snapshot of recurring **FND-061 Evidence Authorization** PR check failures and compile-first trends — for agents and release triage, not buyer assurance. Regenerate after heavy merge windows; counts are point-in-time.

# FND-061 PR check failure digest

**Captured window:** 2026-12-06 UTC through 2026-12-07 ~14:45 UTC (`FND-061 Evidence Authorization` workflow).

**How to refresh (approximate):**

```bash
gh run list --workflow "FND-061 Evidence Authorization" --created YYYY-MM-DD --limit 150 \
  --json conclusion,databaseId,createdAt,displayTitle
# For failures: gh run view <id> --log-failed | rg 'error CS'
```

Also compare **CI** and **FND-011** on the same SHA when FND-061 is red — many are **cascade compile** failures, not authorization regressions.

---

## Outcome counts (last ~150 runs in window)

| Conclusion | Count |
|------------|------:|
| failure | 124 |
| success | 4 |
| cancelled | 22 |
| in-flight / pending | remainder |

**Interpretation:** Most failures never ran authorization tests. Job `authorization-before-evidence` failed at **`AuthorizationTests.proj` Release compile** (`scripts/ci/AuthorizationTests.proj`).

---

## Error signature frequency (sampled from failed job logs)

| Signature | Approx. hits | Likely cause |
|-----------|-------------:|--------------|
| **CS1503** | 142 | Argument/type mismatch on parallel trust-spine / governance branches |
| **CS1912** | 124 | Duplicate initializer / member in object initializer churn |
| **Duplicate** (attribute) | 84 | Parallel merges (e.g. duplicate `[SkippableFact]`) |
| **CS0104** | 51 | `IFindingsOrchestrator` ambiguous (`Decisioning.Interfaces` global using vs `Core.Persistence.Ports`) |
| **CS0579** | 13 (Dec 7 AM sample) | Duplicate `SkippableFact` on `SecureNowSqlOfflineQuestionReplayTests` (fixed on master via #9969) |
| **CS0105** | 6 | Duplicate `using` (e.g. `System.Data` in `NoOpRiskExceptionRepository` on branch) |
| **CS7036** | 6 | Missing ctor arg after API/signature drift on branch |
| **CS0246** (xUnit) | cluster Dec 6 | New test file missing `using Xunit` / project global usings (`HostedAzureEffectiveNetworkResponseTests`) |

---

## Trends and repo mitigations

| Trend | Mitigation |
|-------|------------|
| **CS0104** canonical port migration | #9811 DI service-key guard; #9812/#9819 alias fixes; #9994 ambiguous bare `IFindingsOrchestrator` guard when `Api.Tests` imports `Core.Persistence.Ports` without canonical type alias |
| **CS0579 / CS0105 / CS1912** parallel-agent hygiene | Short-lived on feature branches; run `AuthorizationTests.proj` before large merge batches |
| **CS0246** xUnit in new tests | `ArchLucid.Integrations.AzureExtractor.Tests/GlobalUsings.cs` (`global using Xunit`) |
| **Cancelled / queued** push corset | Runner backlog and `master` merge churn — not product regressions |

---

## Monitoring heuristics

- After heavy merge nights, re-sample FND-061 if **success / (success + failure)** on **completed** (non-cancelled) runs drops below ~**80%**.
- Treat **FND-011** red on a PR as **compile cascade** until FND-061 compile is green on that commit.
- **`master` push corset** (`UI typecheck on push`) does not run **.NET push corset** (RC branches only) — use **PR CI**, **FND-061**, or **RC tip crockpot** for Release compile evidence on trunk.