> **Scope:** Contributor-reference — Release smoke path (Change Set 56R) - full detail, tables, and links in the sections below.

> **Spine doc:** [`START_HERE.md`](../START_HERE.md).


# Release smoke path (Change Set 56R)

One **deterministic** end-to-end check for **pilot / commercial confidence** on **ArchLucid** (not full coverage). Implemented as **`scripts/release-smoke.ps1`** / **`scripts/release-smoke.cmd`** (run **`.\scripts\release-smoke.ps1`** or **`scripts\release-smoke.cmd`** from repo root).

**For pilots:** Use **`run-readiness-check`** first (faster — no temporary API). Use **`release-smoke`** when you have **SQL** and want one scripted Gate 1 path (HTTP create→commit + artifact check). If the script fails, copy the **`--- FAILURE (triage) ---`** block (**Stage**, **Category**, **Next:**) into your report — see [PILOT_GUIDE.md](customer-facing/PILOT_GUIDE.md#when-you-report-an-issue).

**What it verifies**

1. **Release build** — whole solution (`build-release`), then **demo workspace doc parity** — **`scripts/demo-workspaces/Validate-DemoWorkspacesDoc.ps1`** ensures **`docs/go-to-market/DEMO_WORKSPACES.md`** still cites the pinned **`fixtures/demo-workspaces/demo-workspaces.fixture.manifest.json`** GUID anchors (same gate as CI **`demo-workspaces-fixture-parity`** doc step). Manifest vs SQL seed counts are enforced by **`DemoWorkspaceFixtureManifestParityTests`** inside the Core test step below.
2. **Production-like config lint** — **`scripts/ci/Invoke-ConfigLintProofStep.ps1`** runs **`archlucid config lint --profile production-like-hosted-pilot`** against **`fixtures/release-candidate/appsettings.json`** (RC baseline shape). **Blocking findings fail the gate**; advisory findings are logged but non-blocking. Artifacts: **`artifacts/release-readiness/config-lint-production-like-hosted-pilot.json`** and **`.md`**.
3. **Core-tier tests** — **fast core** (`Suite=Core`, excluding Slow + Integration), in **Release**, matching the usual first gate.
4. **Optional: full Core** — `-FullCore` adds `Suite=Core` (may require SQL for integration tests).
5. **Architect workspace** — when Node is on `PATH`: `npm ci`, **Vitest**, **`npm run build`** (production bundle). Skip with **`-SkipUi`**.
6. **API readiness** — starts the **`ArchLucid.Api`** project (Release, **http** profile, port **5128**), waits for **`GET /health/ready`** and **`GET /health/live`**. **Readiness** includes the primary SQL check plus **`sql_system_plane`** when **`ArchLucid:SqlTopology:Mode=SystemWithPerTenantCatalogs`** (proves **ConnectionStrings:ArchLucidSystem** independently of tenant routing). **Single-catalog** dev/test skips the system-plane probe as redundant with **`database`**.
7. **Sample review (Gate 1)** — CLI **`new ArchLucidSmokeRc`**, then HTTP **Guided** workspace + **`POST /v1/architecture/request`** (Sql StorageProvider; authority pipeline commits inline). Fallback finalize when status is **ReadyForCommit**.
8. **Artifacts** — **`GET /v1/architecture/review/{runId}`** must show **`goldenManifestId`**; **`GET /v1/artifacts/signed-review-records/{manifestId}`** must return **â‰¥ 1** descriptor.
9. **Run-export durable outbox** — enqueue blob push to a non-loopback Azure Blob HTTPS SAS URL, poll **`dbo.RunExportBlobPushOutbox`** for dead-letter (controlled failure path; proves worker + schema wiring). Simulator Gate 1 runs that 409 on career honesty fall back to SQL enqueue of the same outbox row shape.
10. **Optional: Playwright (mock)** — **`-RunPlaywright`** runs **`archlucid-ui`** **`npm run test:e2e`** (mock/fixture loopback) **after** the steps above.
11. **Optional: Playwright (live API parity)** — **`-LivePlaywright`** or **named `-Profile LiveUiSql`** runs **`npm exec playwright test`** against **`playwright.config.ts`** with **`LIVE_API_URL`** (defaults to **`-ApiBaseUrl`**). Mirrors **`ci.yml`** **`ui-e2e-live`** for **`live-api-*.spec.ts`** while reusing the smoke-started API when **`-SkipE2E`** is omitted. Equivalent convenience entry points: **`scripts/release-smoke-live-ui-sql.ps1`** / **`scripts/release-smoke-live-ui-sql.cmd`**. **`LIVE_API_KEY`** / **`LIVE_JWT_TOKEN`** remain optional — auth subset specs skip when unset (same as CI). Not run by default.
12. **Evidence summary footer** — on success, the script prints a short **`Release smoke evidence summary`** stating which gates validated and what was **not** asserted (default smoke still skips live parity unless **`LiveUiSql` profile** / **`-LivePlaywright`** / **`-RunPlaywright`** as applicable).
13. **Optional machine-readable result** — pass **`-ResultOut artifacts/release-smoke/result.json`** to emit JSON + companion Markdown via **`scripts/Write-ReleaseSmokeResultReport.ps1`** (attach to release notes; do not commit by default).
14. **Optional pilot-critical performance evidence** — after smoke, run **`python scripts/ci/build_pilot_critical_performance_evidence.py --timings-json <path> --json-out artifacts/release-readiness/pilot-critical-performance-evidence.json --markdown-out artifacts/release-readiness/pilot-critical-performance-evidence.md`** or use **`scripts/ci/Invoke-FirstPilotPerformanceBudgetSmoke.ps1`** to seed simulator timings. This is **pilot-critical smoke evidence**, not a load-test substitute; severe timeouts surface as **WARN** or **HOLD** in **`rc-evidence-signoff-bundle.json`** (TB-317/TB-319).

### Does passing `release-smoke` prove UI ↔ SQL parity?

<a id="release-smoke-ui-sql-parity"></a>

**No** — unless you independently run **`live-api-*.spec.ts`** against a live **`ArchLucid.Api` + SQL**.

| What ran | Validates API + CLI + artifacts from steps 5–7 (same smoke process)? | Validates operator **browser** against **that** SQL-backed API (`live-api-*.spec.ts`)? |
|----------|----------------------------------------------------------------------|----------------------------------------------------------------------------------------|
| **`scripts/release-smoke.ps1`** (default; no `-RunPlaywright`) | **Yes** | **No** (no live Playwright lane) |
| **`scripts/release-smoke.ps1 -RunPlaywright`** | **Yes** for API/CLI; **`-RunPlaywright`** then runs **`npm run test:e2e`** (**mock**/fixture loopback — [Â§ What `-RunPlaywright` exercises](#what--runplaywright-actually-exercises-57r)) | **No** — mocks do not call the smoke API instance |
| **`scripts/release-smoke.ps1 -LivePlaywright`** when **`-SkipE2E`** omitted | **Yes** | **Yes** — **`live-api-*.spec.ts`** via **`playwright.config.ts`** / **`npm exec playwright test`** and **`LIVE_API_URL`** (**`-ApiBaseUrl`** default); same chromium project as **`ui-e2e-live`** |
| **`scripts/release-smoke.ps1 -Profile LiveUiSql`** (aliases **`scripts/release-smoke-live-ui-sql.ps1`** / **`scripts/release-smoke-live-ui-sql.cmd`**) **without** `-SkipE2E -SkipUi` | **Yes** (identical API/CLI/artifact gates; implicitly enables `-LivePlaywright`) | **Yes** |
| **`scripts/release-smoke.ps1 -Profile ReleaseCandidate`** (alias **`scripts/release-smoke-rc.ps1`**) **with mandatory `-ResultOut`** | **Yes** | **Yes** — RC signoff profile; emits `evidenceKind: live-ui-sql-parity` |
| CI **`ui-e2e-live`** / **`ui-e2e-live-apikey`** / **`ui-e2e-live-jwt`** (`live-api-*.spec.ts`) | N/A (different entry point) | **Yes** |

**One-minute answer:** passing **`scripts/release-smoke.ps1`** with neither mock nor live playwright flags does **not** replace **`ci.yml`** **`live-api-*.spec.ts`** gates. Use **`-LivePlaywright`** **or** the named **`LiveUiSql` profile / wrapper scripts** to mirror **`ui-e2e-live`** against the smoke-started **`ArchLucid.Api`** locally when SQL plus Node/Chromium prerequisites are satisfied. Canonical live path: **[LIVE_E2E_HAPPY_PATH.md](LIVE_E2E_HAPPY_PATH.md)**; tier table: **[TEST_EXECUTION_MODEL.md](TEST_EXECUTION_MODEL.md)**.

**Not included (unless opted in):** Playwright (**`-RunPlaywright`** mock lane or **`-LivePlaywright`** live parity lane), SQL container contract tests, multi-tenant matrix, performance — by design.

### What `-RunPlaywright` actually exercises (57R)

The Playwright suite is **operator-journey smoke** for the Next shell: **home**, **run → manifest → back**, **manifest with empty artifact list**, **compare** (prefill, structured/legacy outcomes, stale-input warning), and **compare + Explain (AI)** via mocked **`/api/proxy`** — all with **deterministic fixtures** and a **loopback TypeScript mock** (`archlucid-ui/e2e/`), **not** the live **`ArchLucid.Api`** started in steps 5–6. Passing it does **not** imply the UI was validated against the same SQL-backed API instance used for the CLI smoke.

It is **not** a full browser regression suite. Authoritative detail: **[archlucid-ui/docs/TESTING_AND_TROUBLESHOOTING.md](../../archlucid-ui/docs/TESTING_AND_TROUBLESHOOTING.md)** — **[Â§8 — E2E tests (mock vs live parity)](../../archlucid-ui/docs/TESTING_AND_TROUBLESHOOTING.md#8-e2e-tests-playwright)**.

---

## Linux / Cloud Agent (Gate 1 witness)

Cursor Cloud VMs and Linux CI agents are **Linux**. The canonical script remains **`scripts/release-smoke.ps1`** (PowerShell 7).

**One-time:** install `pwsh` per [`docs/engineering/AGENTS.md`](../engineering/AGENTS.md) (Cloud Agent section).

**Full smoke (preferred on Linux):**

```bash
export ARCHLUCID_SMOKE_SQL='Server=localhost,1433;Database=ArchLucid;User Id=sa;Password=...;TrustServerCertificate=True;'
./scripts/release-smoke.sh
```

Equivalent:

```bash
pwsh -NoProfile -File scripts/release-smoke.ps1
```

**Partial substitute (compile + fast core only — not Gate 1):**

```bash
bash scripts/ci/run_push_corset_dotnet.sh
```

**FND-116 conflict gate (no SQL — agent / pre-push spot check):**

```bash
export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.Application.Tests/ArchLucid.Application.Tests.csproj -c Release --no-restore \
  --filter 'FullyQualifiedName~Fnd116CrossProductConflictGateHarnessTests|FullyQualifiedName~Fnd116MountedExportConflictGateTests'
```

Oracle ↔ SQL pairing when disposable API SQL is available: `tests/assurance/fnd116/SQL_PAIRING.md` and workflow `pr-focused-api-sql.yml`.

After Gate 1 produces a sealed run, optional **FND-110** supersession pin proof: [FND110_LIVE_SUPERSESSION_PROOF.md](../assurance/FND110_LIVE_SUPERSESSION_PROOF.md). Ops curl placeholders (no secrets): `python3 scripts/assurance/print_fnd110_live_supersession_proof_template.py`.

**Optional agent slices (no SQL):** run **`bash scripts/ci/run_optional_agent_slices.sh`** from repo root (FND-116 oracle, FND-111 preview parity, FND-110 in-memory HTTP pin, FND-118 scoped-absence harness). Index: [FND_ASSURANCE_AGENT_SLICES.md](../assurance/FND_ASSURANCE_AGENT_SLICES.md). FND-115 workbench contradiction mocks run in CI workflow `pr-fnd115-architecture-hub-contradiction.yml` (hub / diagrams / drift / diagram-reconcile matrix). Manual catalog: **Actions → FND assurance manual slice catalog** (`.github/workflows/fnd-assurance-manual-slice-catalog.yml`). Not part of default `release-smoke.ps1` unless you add `-RunPlaywright` with a targeted grep.

**Access-path witness without local SQL:** rely on CI **`private-beta-access-on-push.yml`** (`Operator UI: private-beta access-path (JwtBearer)`). Triage: [`docs/runbooks/PRIVATE_BETA_TRUNK_SMOKE.md`](../runbooks/PRIVATE_BETA_TRUNK_SMOKE.md).

Attach success artifacts to RC per [`docs/runbooks/GATE_1_SHIP_GATE_EVIDENCE.md`](../runbooks/GATE_1_SHIP_GATE_EVIDENCE.md).

---

## Prerequisites (full smoke)

- **.NET 10 SDK**
- **SQL Server** and a valid **`ConnectionStrings:ArchLucid`**-style string for the **E2E** block
- **Node.js 22+** (optional; UI steps skipped if `node` is missing unless **`-SkipUi`**)
- **Port 5128** free (or override **`-ApiBaseUrl`** and ensure the API profile matches — default script assumes **5128**)

---

## Environment variables

| Variable | Purpose |
|----------|---------|
| **`ARCHLUCID_SMOKE_SQL`** | Preferred: ADO.NET connection string for the temporary API process |
| **`ConnectionStrings__ArchLucid`** | Alternative if already set in the shell |
| **`ConnectionStrings__ArchLucidSystem`** | Required for smoke API only when **`ArchLucid:SqlTopology:Mode=SystemWithPerTenantCatalogs`** (control-plane catalog). Optional for default single-catalog smoke. |
| **`ArchLucid__AuthorityPipeline__DurableTask__GrpcEndpoint`** | Required when using **`-AuthorityPipelineDtfSmoke`**: Durable Task gRPC address for the temporary API (staging / worker validation). Not set by the script — you provide it. |

You can also pass **`-SqlConnectionString '...'`** (quote for special characters).

---

## Commands (repo root)

**Full smoke (E2E + UI when Node present):**

```powershell
$env:ARCHLUCID_SMOKE_SQL = 'Server=localhost,1433;Database=ArchLucid;User Id=sa;Password=...;TrustServerCertificate=True;'
.\scripts\release-smoke.ps1
```

**Staging SQL + DTF path (optional):** with tenant SQL resolved as usual, set **`ArchLucid__AuthorityPipeline__DurableTask__GrpcEndpoint`** to your Durable Task worker/scheduler gRPC URL, then:

```powershell
.\scripts\release-smoke.ps1 -AuthorityPipelineDtfSmoke
```

The script sets **`ArchLucid__AuthorityPipeline__OrchestratorBackend=DurableTask`** for the temporary API process only (**`-SkipE2E`** is incompatible). See **`docs/runbooks/PRODUCTION_DEPLOYMENT.md`** (Part A — Authority pipeline section).

**CI parity (TB-922):** `ArchLucid.Host.Composition.Tests` boots SQL composition with `OrchestratorBackend=DurableTask` and validates the DI graph; `ArchLucid.Architecture.Tests` asserts `DtfAuthorityRunOrchestrator` still implements `IAuthorityRunOrchestrator` so the seam cannot bit-rot before a gated **TB-924** cutover.

**Windows CMD:** connection strings contain `;` — avoid inline `set` (it breaks at the first semicolon). Prefer PowerShell above, or run **`scripts/release-smoke.cmd`** after setting the variable in PowerShell / System Properties. The **`.cmd`** wrapper invokes **`scripts/release-smoke.ps1`** with `%*`; you can pass **`-SqlConnectionString '...'`** from CMD if quoted carefully.

**CI-style: include full Core suite (after fast core):**

```powershell
.\scripts\release-smoke.ps1 -FullCore
```

**Without E2E (no SQL / no API start):**

```powershell
.\scripts\release-smoke.ps1 -SkipE2E
```

**Without UI (faster agent/headless):**

```powershell
.\scripts\release-smoke.ps1 -SkipUi
```

**Combine:**

```powershell
.\scripts\release-smoke.ps1 -SkipE2E -SkipUi
```

**Optional release evidence bundle (documented checks + sample tests):** [RELEASE_EVIDENCE_SUMMARY.md](RELEASE_EVIDENCE_SUMMARY.md), `scripts/Invoke-ReleaseEvidenceSummary.ps1`, and `scripts/Invoke-RealLlmEvidenceGate.ps1`.

**Named live UI-SQL parity profile** (implies **`-LivePlaywright`**, forbids **`-SkipUi`** and **`-SkipE2E`**, fail-fast tenant SQL plus Node/Chromium prerequisites before binding the smoke API):

```powershell
.\scripts\release-smoke.ps1 -Profile LiveUiSql
.\scripts\release-smoke-live-ui-sql.ps1
```

For pilot handoff, prefer emitting a result artifact so the parity claim is attachable:

```powershell
.\scripts\release-smoke-live-ui-sql.ps1 -ResultOut artifacts/first-pilot-proof/live-ui-sql-result.json
```

**Include Playwright mock suite after UI (+ API smoke when not skipped):**

```powershell
.\scripts\release-smoke.ps1 -RunPlaywright
```

**Include Playwright live API parity suite** (**same **`live-api-*.spec.ts`** lane as CI **`ui-e2e-live`**) against the temporary smoke API:

```powershell
.\scripts\release-smoke.ps1 -LivePlaywright
```

Both switches may be combined (mock suite runs first, then live suite).

With **`-SkipE2E`**, **`-LivePlaywright`** is skipped with a warning (no API to target). Omit **`-SkipE2E`** when you need Playwright after steps 5–7.

---

## Parameters

| Switch / param | Effect |
|----------------|--------|
| **`-SqlConnectionString`** | SQL for E2E API process |
| **`-ApiBaseUrl`** | Default `http://localhost:5128` |
| **`-SkipE2E`** | Build + tests (+ UI) only; no API/CLI/artifact checks |
| **`-SkipUi`** | No `npm ci` / Vitest / `next build` |
| **`-RunPlaywright`** | After other steps: **`archlucid-ui`** Playwright E2E (**`CI=1`**, mock config); see [What `-RunPlaywright` actually exercises](#what--runplaywright-actually-exercises-57r) |
| **`-LivePlaywright`** | After steps 5–7 (skipped when **`-SkipE2E`**): **`npm exec playwright test`** (**`live-api-*.spec.ts`**) with **`playwright.config.ts`** and **`LIVE_API_URL`** (defaults from **`-ApiBaseUrl`**); **`AgentExecution__Mode=Simulator`** on child API; **`ASPNETCORE_ENVIRONMENT=Development`** (script default). **`LIVE_API_KEY`** / **`LIVE_JWT_TOKEN`** optional. |
| **`-Profile LiveUiSql`** | Same parity lane as **`LivePlaywright`** (after steps 5–7); also runs **`npm exec playwright install chromium`** before launching the smoke API whenever UI built; prints **evidence summary** banner on completion. Forbidden with **`-SkipUi`**/**`-SkipE2E`**. Requires **`-ResultOut`** when used for RC signoff. Equivalent convenience entry:**`scripts/release-smoke-live-ui-sql.ps1`**. Combine with **`RunPlaywright`** only when you intentionally want mock + live back-to-back. |
| **`-Profile ReleaseCandidate`** | RC alias for **`LiveUiSql`** parity lane; **requires `-ResultOut`**. Convenience wrapper: **`scripts/release-smoke-rc.ps1`**. Result JSON uses **`evidenceKind: live-ui-sql-parity`**. |
| **`-ResultOut`** | **Required** for **`LiveUiSql`** / **`ReleaseCandidate`** profiles. Writes JSON + Markdown via **`Write-ReleaseSmokeResultReport.ps1`**. |
| **`-AuthorityPipelineDtfSmoke`** | Before starting the smoke API: requires **`ArchLucid__AuthorityPipeline__DurableTask__GrpcEndpoint`** in the environment; sets **`ArchLucid__AuthorityPipeline__OrchestratorBackend=DurableTask`** for the temporary **API** process. Forbidden with **`-SkipE2E`**. |
| **`-FullCore`** | After fast core, run **`dotnet test` —filter `Suite=Core`** |

---

## Relation to other scripts

| Script | Role |
|--------|------|
| **`run-readiness-check`** | Release build + fast core + Vitest only (no E2E API, no artifact assertion) |
| **`package-release`** | Publish API to `artifacts/release/api/` |
| **`scripts/release-smoke-live-ui-sql(.ps1/.cmd)`** | Wrapper that forwards **`scripts/release-smoke.ps1 -Profile LiveUiSql`** (+ optional **`RunPlaywright`**) |
| **`scripts/release-smoke-rc(.ps1/.cmd)`** | RC wrapper: **`-Profile ReleaseCandidate`** + mandatory **`-ResultOut`** for live UI↔SQL parity evidence |

---

## CD synthetic smoke (GitHub → Azure Container Apps)

GitHub Actions workflows **`.github/workflows/cd.yml`** and **`cd-staging-on-merge.yml`** run **post-deploy validation** when **`SMOKE_TEST_BASE_URL`** is set on the environment. The implementation is **`scripts/ci/cd-post-deploy-verify.sh`** (documented in **`docs/DEPLOYMENT_CD_PIPELINE.md`**):

1. **`GET …/health/live`** — HTTP **200**; response excerpt logged on failure.
2. **`GET …/health/ready`** — HTTP **200** and JSON **`.status` must be `"Healthy"`** (not merely “reachable”); per-check **`entries[].status`** lines are printed when the overall status is not Healthy.
3. **`GET …/openapi/v1.json`** — HTTP **200** (fails closed if the host does not expose OpenAPI in that environment).
4. **`GET …/version`** — HTTP **200**; full version JSON logged in compact form for traceability.
5. **`GET …{SMOKE_SYNTHETIC_PATH}`** when that path is not **`/version`** — HTTP **200**.

Optional retries: repository variables **`CD_POST_DEPLOY_MAX_ATTEMPTS`** and **`CD_POST_DEPLOY_RETRY_WAIT_SECONDS`**.

If validation fails and **`CD_ROLLBACK_ON_SMOKE_FAILURE`** is **true**, the workflow attempts to **deactivate the new API revision** and, when **`CONTAINER_APP_WORKER_NAME`** is configured, the **worker** revision updated in the same deploy. This is **not** a substitute for full **release-smoke** above — it is an **automated gate** after deploy with logs aimed at first-line diagnosis.

---

## Failure triage (script output)

Both **`scripts/release-smoke.ps1`** and **`scripts/run-readiness-check.ps1`** use shared helpers in **`scripts/OperatorDiagnostics.ps1`**.

- **Phases** are labeled **`[step/total]`** in the log (e.g. **`[5/6]`**) so you can see **which gate failed first**.
- On failure, a **`--- FAILURE (triage) ---`** block prints **`Stage`**, **`Category`** (e.g. `ReadinessTimeout`, `Misconfiguration`, `TestFailure`), and **`Next:`** bullet hints.
- **`ReadinessTimeout`:** after the triage block, a **readiness probe snapshot** runs: **`GET /health/ready`** and **`GET /health`** with HTTP status and the **first unhealthy check** (alphabetically among failing entries), matching the API’s detailed health JSON (`entries[].name`, `status`, `description`, `error`).

Deterministic behavior is unchanged: same step order, same filters, same timeouts; diagnostics are **additive**.

---

## Troubleshooting

- **API exits before ready:** wrong SQL string, migrations failing, or port in use — watch for a separate console if you run API manually; the smoke script starts a **hidden** `dotnet run` (stdout not shown). Re-run with **`-SkipE2E`** and start the API yourself to read logs, or temporarily change the script to use a visible window for debugging.
- **`OTEL_SDK_DISABLED=true`:** some Cloud Agent images set this; OpenTelemetry then returns **NoopTracerProvider** and Core **`ObservabilityTraceSamplingConfiguratorTests`** fail. **`release-smoke.ps1`** clears the variable for its process (and the temporary API). Unset it manually when running those tests outside the smoke script.
- **Gate 1 create fails:** API must be **`Development`** with **`ArchLucid__StorageProvider=Sql`** (script sets both). Confirm the SQL catalog exists and create brief is ≥100 characters of architecture context.
- **Zero artifacts:** synthesis or persistence regression — check API logs for the smoke **`RunId`**.
- **Config lint failure (Step 2):** inspect `artifacts/release-readiness/config-lint-production-like-hosted-pilot.md` for blocking rows; fix RC baseline fixture or validate deployed config with the same profile before signoff.
- **SQL scalar helper (artifact count / outbox):** Gate 1 uses **`tools/ArchLucid.SqlScalar`** (not `Add-Type` of `Microsoft.Data.SqlClient` into pwsh — that fails on Linux Cloud Agents). Build with `dotnet build tools/ArchLucid.SqlScalar/ArchLucid.SqlScalar.csproj -c Release` if the helper is missing.
- **Outbox timeout (Step 8):** ensure the temporary API hosted worker is running, then re-check `dbo.RunExportBlobPushOutbox` for the smoke **`RunId`**.
- **Playwright fails:** ensure browsers are installed (**`npx playwright install`** in **`archlucid-ui`**) and port **3000** is free for the test **`webServer`**.

More: [TROUBLESHOOTING.md](../runbooks/TROUBLESHOOTING.md), [customer-facing/customer-facing/PILOT_GUIDE.md](customer-facing/PILOT_GUIDE.md).
