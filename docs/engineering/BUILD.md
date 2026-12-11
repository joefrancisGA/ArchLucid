> **Scope:** Build & project hygiene for **ArchLucid contributors and internal engineers** - full detail, tables, and links in the sections below.

> **Spine doc:** [`START_HERE.md`](../START_HERE.md).

> **Audience banner — read first.** ArchLucid is a **SaaS** product. **Customers, evaluators, and sponsors never run `dotnet build`, `npm ci`, Docker, or local SQL.** This document is the **contributor / internal-engineer** build & test hygiene reference. Customer-facing entry points are **[`START_HERE.md`](../START_HERE.md)** "Audience split" and the website at `archlucid.net`.

# Build & project hygiene

> **Product naming:** Documentation refers to the product as **ArchLucid**. Phase 7 application rename closed **2026-04-19**; greenfield IaC uses **`archlucid`** Terraform labels only ([`V1_DEFERRED.md`](../library/V1_DEFERRED.md) §3).

See also [TEST_STRUCTURE.md](../library/TEST_STRUCTURE.md) for test categories and filtering, **[TEST_EXECUTION_MODEL.md](../library/TEST_EXECUTION_MODEL.md)** (54R) for Core / Fast core / Integration / SQL / Full regression scripts and CI alignment, and **[RELEASE_LOCAL.md](../library/RELEASE_LOCAL.md)** (56R) for `build-release` / `package-release` / `run-readiness-check`.

**API controllers:** Keep MVC controllers under **`ArchLucid.Api/Controllers/`**, grouped into **area subfolders** (**`Authority/`**, **`Governance/`**, **`Alerts/`**, **`Admin/`**, **`Advisory/`**, **`Evolution/`**, **`Planning/`**) with namespaces **`ArchLucid.Api.Controllers.{Area}`**. Do not add a second top-level `Controllers` tree that differs only by casing (Windows/Linux path case).

**RunComparisonController** intentionally depends on three application services (`IEndToEndReplayComparisonService`, `IEndToEndReplayComparisonSummaryFormatter`, `IEndToEndReplayComparisonExportService`) rather than a single facade, for clarity and testability.

## Compiler quality (warnings as errors)

Root **`Directory.Build.props`** enables:

| Property | Purpose |
|----------|---------|
| **`TreatWarningsAsErrors`** | **All warnings are errors** — the build fails on any C# compiler or analyzer warning. |
| **`AnalysisLevel`** | `latest` — use the current Roslyn analyzer baseline shipped with the SDK. |
| **`EnforceCodeStyleInBuild`** | IDE-style analyzers (`.editorconfig`) run during **`dotnet build`**, not only in the editor. |

**Suppressions:** Do **not** disable warnings globally in `Directory.Build.props`. If a warning is **known-acceptable** for a single project only (e.g. NSwag-generated code, a constrained test utility), add a `NoWarn` property to that project’s **`.csproj`** (e.g. `NoWarn` with `$(NoWarn)` plus specific `CA`/`CS` codes) and **document the reason** in an XML comment beside it (or extend this section). **`ArchLucid.Api.Client`** already suppresses **1591** (missing XML documentation) for generated HTTP client types; add further codes there **only** when they come from **`Generated/`** output after OpenAPI/NSwag changes.

Verify locally with a Release build (matches typical CI compile strictness):

```bash
dotnet build ArchLucid.sln -c Release
```

## Hosting misconfiguration warnings (staging / production-like)

**ArchLucid.Api** logs non-blocking **`[HostingMisconfiguration]`** warnings (via **`ProductionLikeHostingMisconfigurationAdvisor`**) after configuration validation succeeds. This **does not** change authentication defaults or CORS policy — visibility only.

| Signal | When a warning is emitted |
|--------|---------------------------|
| **Host profile** | **`ASPNETCORE_ENVIRONMENT`** (or **`DOTNET_ENVIRONMENT`**) is **Production** or **Staging**, **`ARCHLUCID_ENVIRONMENT`** is **Production** or **Staging**, or the environment name matches **`HostingEnvironmentNamePatterns`** (contains **`prod`**, excludes **`non-production` / `nonproduction`**) — same production-like idea as **`AuthSafetyGuard`**. Pure **Development** is skipped unless **`ARCHLUCID_ENVIRONMENT`** or the host name triggers production-like rules. |
| **CORS** | **`Hosting:Role`** is not **Worker** and **`Cors:AllowedOrigins`** has no non-empty entries — browser SPAs cannot use the API cross-origin until operators add trusted origins. |
| **JWT** | **`ArchLucidAuth:Mode`** is **JwtBearer** and neither **`ArchLucidAuth:Authority`** nor **`ArchLucidAuth:JwtSigningPublicKeyPemPath`** is set — JWT validation cannot succeed. |
| **API key mode mismatch** | **`ArchLucidAuth:Mode`** is **ApiKey** but **`Authentication:ApiKey:Enabled`** is **false**. |

**`archlucid doctor`** repeats the same advisory text after **GET /health/live** returns 2xx, evaluating **`ProductionLikeHostingMisconfigurationAdvisor.DescribeWarnings`** against this process’s environment variables (align shell env with the API container when debugging).

**Fail-fast rules (unchanged):** **`AuthSafetyGuard`** still throws outside **Development** for **`ArchLucidAuth:Mode=DevelopmentBypass`** and **`Authentication:ApiKey:DevelopmentBypassAll=true`**. **Production** continues to enforce **`ArchLucidConfigurationRules`** (including **`Cors:AllowedOrigins`** for API hosts).

## Full solution

```bash
dotnet restore
dotnet build
dotnet test
```

### Solution filters (partial `.NET` load)

**`ArchLucid.sln`** remains canonical for CI and release. For faster IDE / CLI loops, use **`*.slnf`** next to it (filtered solution — see [filtered solutions](https://learn.microsoft.com/visualstudio/ide/filtered-solutions)):

| File | Scope |
|------|--------|
| **`ArchLucid.Core.slnf`** | Contracts, Core, Application, **`ArchLucid.TestSupport`**, matching `*.Tests` |
| **`ArchLucid.Backend.slnf`** | Full product + hosts + integrations + tests (**excludes** benchmarks and Roslyn **Analyzers**) |
| **`ArchLucid.UI.slnf`** | **`ArchLucid.Contracts`** + **`ArchLucid.Api.Client`** (+ **`ArchLucid.Api.Client.Tests`**) for UI↔wire alignment; SPA source is **`archlucid-ui/`** |

**Note:** **`dotnet build`** on a filter still compiles **ProjectReference** dependencies (for example, **`ArchLucid.Application`** references most domain libraries). **`*.slnf`** mainly limits **top-level** projects in the IDE and gives agents a **narrow entry**; CI and full regression stay on **`ArchLucid.sln`**.

```bash
dotnet build ArchLucid.Core.slnf -c Release
dotnet build ArchLucid.Backend.slnf -c Release
```

When you **add or rename** a tracked **`*.csproj`** under the repo root, update the **`projects`** list in affected **`*.slnf`** files. Agent-oriented notes: **`docs/engineering/AGENTS.md`**, **`archlucid-ui/AGENTS.md`**.

**Repo digest (`docs/library/REPO_DIGEST.md`):** Regenerate when the root **`ArchLucid.*`** project set changes (cheap inventory for agents):

```bash
python scripts/repo_digest/build_repo_digest.py
```

**Dev Container:** Optional VS Code / Cursor setup lives in **`.devcontainer/`** — .NET 10 + Node 22; start **`docker compose up -d`** on the host for SQL, Azurite, and Redis (see **`docs/engineering/DEVCONTAINER.md`**).

**Finding-engine template:** Install the local template with **`dotnet new install ./templates/archlucid-finding-engine`**, then **`dotnet new archlucid-finding-engine -n MyFindingEngine`** (class library + xUnit tests).

**CI / supply chain:** GitHub Actions workflow **`.github/workflows/ci.yml`** runs **`scripts/ci/assert_nuget_no_high_critical_vulnerabilities.py`**, which invokes **`dotnet list ArchLucid.sln package --vulnerable --include-transitive --format json`** and **fails only on High or Critical** severities (Low, Moderate, and unknown levels are reported for visibility but do not block the job). Run the same script locally from the repo root after dependency changes. The workflow uses **tiered jobs** (fast .NET core, then full .NET regression with SQL, plus **Vitest** and **Playwright** for `archlucid-ui`); see **[TEST_EXECUTION_MODEL.md](../library/TEST_EXECUTION_MODEL.md)**.

**Merged .NET coverage gates:** After **`dotnet-full-regression`**, the workflow runs **`scripts/ci/assert_merged_line_coverage_min.py`** on merged Cobertura with **77%** merged line minimum (RC28; interim toward V1.1 **95%**); **62%** merged branch and **89%** per-product-package line (**`ArchLucid.Api`**, **`ArchLucid.Mcp`**, **`ArchLucid.Backfill.Cli`**, plus RC interim skips for Cli/Host.Core/Persistence/Application/AgentRuntime/Host.Composition — see **`docs/library/coverage-exclusions.md`**). **`--warn-below-package-line-pct 70`** is below the package floor today, so the advisory band is inactive until raised above **89%**. **`assert_coverage_floor_ratchet.py`** and **`.coverage-floor`** (**78.00** anchor → effective slack vs hard floor) are **enabled** in CI; job is warn-only (`continue-on-error`) (see **`.github/workflows/ci.yml`** `dotnet-coverage-merge` job).

## Real-mode LLM CI and golden cohort (TB-007 partial)

Optional jobs invoke live Azure OpenAI — they are **opt-in** and **never run on fork pull requests** (secrets unavailable).

| Path | Gate | When it runs | Required configuration |
|------|------|--------------|------------------------|
| **Tier 2d — `dotnet-azure-openai-live-post-regression`** | `RealAzureOpenAIEndToEndTests` | After OpenAPI snapshot, merged coverage, and chaos; **`push` / `workflow_dispatch` / `merge_group` only** (not `pull_request`). Shares **`scripts/golden_cohort_budget_probe.py`** ($15/mo cap): runs live tests on probe exit **0/1**; **`::warning::` + skip** on exit **2/3** (workflow stays green). | Repository variable **`ARCHLUCID_CI_REAL_AOAI_ENABLED=true`**; secrets **`ARCHLUCID_CI_REAL_AOAI_ENDPOINT`**, **`ARCHLUCID_CI_REAL_AOAI_KEY`**; optional var **`ARCHLUCID_CI_REAL_AOAI_DEPLOYMENT`**. Budget probe: GitHub **`dev`** environment secrets **`AZURE_CLIENT_ID`**, **`AZURE_TENANT_ID`**, **`AZURE_SUBSCRIPTION_ID`**, **`ARCHLUCID_GOLDEN_COHORT_AZURE_OPENAI_RESOURCE_ID`** (see [`GOLDEN_COHORT_BUDGET.md`](../runbooks/GOLDEN_COHORT_BUDGET.md)). |
| **`ci.yml`** — `cohort-real-llm-gate` (same job id also runs on the **`golden-cohort-nightly.yml`** schedule) | Structural gate + budget probe (no in-job AOAI call) | **Every CI run** (`pull_request`, `merge_group`, `workflow_dispatch`) plus the nightly schedule. Required status check name is the job id. Heavy nightly jobs stay on schedule / dispatch. | See [`docs/runbooks/GOLDEN_COHORT_REAL_LLM_GATE.md`](../runbooks/GOLDEN_COHORT_REAL_LLM_GATE.md); cost cap in **`tests/golden-cohort/budget.config.json`** |
| **`golden-cohort-nightly.yml`** — `cohort-real-llm-live` | Live drift CLI | Manual dispatch with **`run_live_invoke=true`**, or Sunday schedule when **`ARCHLUCID_GOLDEN_COHORT_LIVE_SCHEDULE_ENABLED=true`** | Secret **`ARCHLUCID_GOLDEN_COHORT_API_HOST`**; Azure OpenAI runner env documented in runbook |

**Operator checklist (names only, no values):**

```powershell
.\scripts\ci\verify_real_mode_prereqs.ps1
.\scripts\ci\verify_real_mode_prereqs.ps1 -Profile CiLiveAoai -Strict
.\scripts\ci\verify_real_mode_prereqs.ps1 -UseGitHubCli
```

If a job is skipped, the script output plus [`docs/library/TECH_BACKLOG.md`](../library/TECH_BACKLOG.md) § **TB-007** explain which variable/secret is missing. Do **not** enable merge-blocking real-mode gates without owner approval ([`docs/assessments/LATEST_GPT55.md`](../assessments/LATEST_GPT55.md) Pending Questions — TB-007).

**Local live evidence (owner machine):** follow **[`OWNER_REAL_MODE_EVIDENCE_CHECKLIST.md`](../runbooks/OWNER_REAL_MODE_EVIDENCE_CHECKLIST.md)** — copy **`secrets/local-real-aoai.env.example`** to **`secrets/local-real-aoai.env`** (gitignored), set classic **`https://{resource}.openai.azure.com/`** endpoint + key + deployment, set repo variable **`ARCHLUCID_CI_REAL_AOAI_ENABLED=true`**, then run **`.\scripts\Invoke-RealLlmEvidenceGate.ps1`**. Session template: [`docs/quality/REAL_LLM_SESSION_2026-05-29.md`](../quality/REAL_LLM_SESSION_2026-05-29.md).

**GA / demo workspace release gate (live Playwright `@release-gate`):** `archlucid-ui/e2e/demo-workspace-*.smoke.spec.ts` runs with **`playwright.config.ts`** in **`ci.yml`** `ui-e2e-live` against **DevelopmentBypass** + SQL seed (anchors in **`docs/go-to-market/DEMO_WORKSPACES.md`**). In **`ci.yml`**, `ui-e2e-live` uses **`if: github.event_name != 'pull_request'`** (runs on **`push`** / **`workflow_dispatch`** / **`merge_group`** per your triggers), so associate that check with the branch(es) where you certify GA. Failures block **general-availability readiness** alongside the broader live UI ladder (`scripts/release-smoke.ps1 -LivePlaywright`, **`-Profile LiveUiSql`**). Isolate locally: **`cd archlucid-ui`**, **`npm exec playwright test --grep "@release-gate"`** once ArchLucid.Api is reachable at **`LIVE_API_URL`** (with the demo workspace tenant/workspace/project triple in operator scope).

**Secret scanning:** **`ci.yml`** runs **`scripts/ci/run_gitleaks_ci_git_scan.sh`** (pinned **gitleaks 8.30.1**) over commits reachable from **`origin/${GITHUB_REF_NAME}`** only — not every remote tip **`fetch-depth: 0`** advertises — so RC/manual CI is not blocked by master-only fixture commits. **`.gitleaks.toml`** extends default rules plus narrow allowlists for documented synthetic fixtures. Push corset still uses **`gacts/gitleaks`**. Locally on a branch: **`gitleaks git --config .gitleaks.toml --log-opts=origin/RC55 .`** (substitute your branch).

**SBOM (CycloneDX):** CI uploads **`sbom-dotnet`** (JSON for **`ArchLucid.Api/ArchLucid.Api.csproj`**, matching the API container surface) and **`sbom-npm`** (JSON for **`archlucid-ui`**). Regenerate locally:

```bash
dotnet tool install CycloneDX --tool-path ./.tools-cdx
./.tools-cdx/dotnet-cyclonedx ArchLucid.Api/ArchLucid.Api.csproj -o sbom-dotnet.json
# On Windows the shim may be dotnet-CycloneDX.exe instead of dotnet-cyclonedx.

cd archlucid-ui && npx @cyclonedx/cyclonedx-npm@4.2.1 --output-file sbom-npm.json --ignore-npm-errors
```

Add **`.tools-cdx/`** (or your chosen tool path) to your local ignore habits; do not commit generated BOMs unless your release process requires it.

## OpenTelemetry metrics (`ArchLucid` meter)

The API registers meter **`ArchLucid`** (`ArchLucidInstrumentation.MeterName`). Notable series:

| Metric | Notes |
|--------|--------|
| `archlucid_digest_delivery_succeeded` / `archlucid_digest_delivery_failed` | Tag **`channel`**. |
| `archlucid_alert_evaluation_duration_ms` | Tag **`rule_kind`**: `simple` \| `composite`. |
| `archlucid_governance_resolve_duration_ms` | End-to-end **`EffectiveGovernanceResolver.ResolveAsync`** latency. |
| `archlucid_governance_pack_content_deserialize_cache_hits` / `_misses` | In-resolve dedupe when the same pack **version** appears on multiple assignments (not HTTP-scope cache — see **`NEXT_REFACTORINGS.md`** §230). |
| `archlucid_llm_prompt_tokens_total` / `archlucid_llm_completion_tokens_total` | Aggregate by default; with **`LlmTelemetry:RecordPerTenantTokens=true`**, also emitted **with** `tenant_id` label (cardinality). |

Enable **`Observability:Prometheus:Enabled`** (and exporters) as needed for scraping. SLO-oriented Grafana: **`infra/grafana/dashboard-archlucid-slo.json`**. Production export injection, verification queries, and correlation regression tests: **[`docs/library/OBSERVABILITY.md`](../library/OBSERVABILITY.md)** (ADR 0053 / TB-329–336).

### Worker and Jobs.Cli telemetry parity (TB-336)

**ArchLucid.Worker** and **ArchLucid.Jobs.Cli** register the same **`AddArchLucidOpenTelemetry`** wiring as **ArchLucid.Api**, but they do not share the Api host’s configuration merge chain (`appsettings.Advanced.json` / `appsettings.SaaS.json` are Api-only). In production, **each container** (Api, Worker, Container Apps Jobs) must receive the **same** telemetry export settings — typically **`APPLICATIONINSIGHTS_CONNECTION_STRING`** on every replica and job definition, not only on the Api app.

Verify parity before release:

```bash
python scripts/report_observability_export_readiness.py --environment Production --out artifacts/observability-export-readiness.md
python scripts/ci/tests/test_report_observability_export_readiness.py
```

When **`ProductionValidation:RequireTelemetryExport=true`**, misconfigured Worker or Jobs.Cli hosts **fail startup** the same way as Api (`ProductionDangerousMisconfigurationLint`).

## SQL Server for integration tests (Dapper + API)

There is **no SQLite** test provider: DB-facing tests use **SQL Server** only (`Microsoft.Data.SqlClient`). Pure unit tests stay in-memory / mocked.

Shared resolution lives in **`ArchLucid.TestSupport`** (`SqlServerIntegrationTestConnections`, `SqlServerTestCatalogCommands`, `TestDatabaseEnvironment`).

### Persistence tests (`ArchLucid.Persistence.Tests`)

1. Set **`ARCHLUCID_SQL_TEST`** to a full ADO.NET connection string (including **`Initial Catalog`**), **or**
2. On **Windows**, omit it and the fixture tries **`localhost`** with integrated security first (same implicit default as API integration tests), then **LocalDB** (`(localdb)\mssqllocaldb`, catalog **`ArchLucidPersistenceTests`**).

For tests that change database-wide state, use `SqlServerDisposablePersistenceCollection` and `Category=SqlServerDisposableCatalog` alongside `Category=SqlServerContainer`. Its fixture uses `ARCHLUCID_SQL_TEST` for server and authentication only, creates and verifies a unique migrated catalog, and drops only the catalog it created. Run this group against a dedicated test server with catalog create/drop access. A configured server that cannot provision the catalog produces a fixture setup error, not a skipped test or a product assertion failure.

Use the category filters to run the SQL profiles separately:

| Profile | Filter within `Category=SqlServerContainer` |
| --- | --- |
| Ordinary repository tests | `Category!=SqlServerDisposableCatalog&Category!=SqlServerFreshSchema&Category!=SqlServerTenantTopology&Category!=FaultInjection&Category!=Benchmark` |
| Database-wide mutations | `Category=SqlServerDisposableCatalog` |
| Fresh schema bootstrap | `Category=SqlServerFreshSchema` |
| Multi-catalog tenant topology | `Category=SqlServerTenantTopology` |
| Dependency recovery drill | `Category=FaultInjection` (still opt-in) |

For example, run `dotnet test ArchLucid.Persistence.Tests -c Release --filter 'Category=SqlServerContainer&Category=SqlServerDisposableCatalog'` for the database-wide group. The unfiltered SQL category still includes every profile.

**CI:** The **`dotnet-full-regression`** job in **`.github/workflows/ci.yml`** sets **`ARCHLUCID_SQL_TEST`** against the **SQL Server 2022** service container (corset build/test shards do not start SQL). **`guards-pre-corset`** runs text/Python guards in parallel with Tier **0.x** Terraform/OpenAPI; **`dotnet-fast-core-build`** **`needs`** that job plus Terraform validate so invalid IaC or policy drift fails before corset **restore/build** and parallel **fast-core test** shards.

### Terraform posture tier (`posture_tier`, TB-903)

Each production-like Terraform root under **`infra/terraform-*`** declares **`posture_tier`** (`dev` | `staging` | `production`) and **`check`** blocks in **`posture_checks.tf`** that fail **`terraform plan`** when production or staging posture-critical flags are off (monitoring stack, per-RG consumption budgets, Front Door WAF, secondary region stack, SQL failover group, private endpoints / public-access closure).

- Set **`posture_tier`** explicitly in environment **`*.tfvars`** (see **`production.tfvars.example`** / **`staging.tfvars.example`** per root).
- Documented exceptions use **`posture_waivers`** (each entry requires **`id`** + **`reason`**); staging SQL failover drill windows may use waiver id **`staging-sql-failover-drill-window`** (pairs **TB-905**).
- **`infra/terraform-private`** closes public network access on SQL, storage, and Key Vault when **`enable_private_data_plane = true`** (`public_access_closure.tf`).
- CI drift guard: `python scripts/ci/assert_terraform_posture_tier_examples.py` (unit tests in **`scripts/ci/tests/test_assert_terraform_posture_tier_examples.py`**).

**API latency tiers (TB-2079):** Machine-readable route tiers live in **`scripts/ci/data/api_latency_tiers.v1.json`** (sourced from **`docs/library/LONG_RUNNING_OPERATIONS_CONTRACT.md`**). Regenerate or edit that JSON when adding Tier C/D HTTP surfaces, mark async accepts with **`[AsyncRequired]`** + **`ProducesResponseType(Status202Accepted)`**, and keep Simulator/CI sync execute/replay on **`tierCSyncPathAllowlist`**. Local check:

```bash
python scripts/ci/check_api_latency_tiers.py
python -m unittest discover -s scripts/ci/tests -p "test_check_api_latency_tiers.py"
```

### Application layer unit tests (`ArchLucid.Application.Tests`)

- **`Suite=Core`** / **`Category=Unit`**: hashing/idempotency helpers and **`ArchitectureRunService`** idempotency paths (replay vs **`ConflictException`**) using mocked coordinators and repositories—no SQL required.

### API integration tests (`ArchLucid.Api.Tests`)

**One-command local SQL regression (Docker):** from repo root run **`scripts/run-full-regression-docker-sql.ps1`** (Windows) or **`scripts/run-full-regression-docker-sql.sh`** (Linux/macOS). These start **`docker compose`** `sqlserver`, set **`ARCHLUCID_SQL_TEST`** to match **`docker-compose.yml`** credentials, then run **`dotnet test ArchLucid.sln`**.

**`ArchLucidApiFactory`** creates an ephemeral database per factory (`ArchLucidTest_*` or `ArchLucidAlertTest_*`) on the **same SQL Server instance** you configure:

| Priority | Variable | Value |
|----------|----------|--------|
| 1 | **`ARCHLUCID_API_TEST_SQL`** | Connection string for server + auth; **`Initial Catalog`** is replaced per factory. |
| 2 | **`ARCHLUCID_SQL_TEST`** | Reuses server and credentials; catalog name is replaced per factory (works well with CI’s single container). |
| 3 | *(Windows only)* | **`localhost`** + integrated security if neither variable is set. |
| — | Linux / macOS | **Must** set **`ARCHLUCID_SQL_TEST`** or **`ARCHLUCID_API_TEST_SQL`** (e.g. Docker SQL Server on `127.0.0.1,1433`). |

**Docker (local):** run SQL Server 2022 (or Azure SQL edge) and point **`ARCHLUCID_SQL_TEST`** at it; API tests will piggyback the same server for ephemeral DBs.

Keep **one DDL source of truth** (`ArchLucid.Persistence/Scripts/ArchLucid.sql` + **`ArchLucid.Persistence/Migrations/*.sql`**) and let **`DatabaseMigrator`** apply embedded migrations to each test database.

## Central Package Management (CPM)

Versions live in **`Directory.Packages.props`**. Project **`.csproj`** files use `<PackageReference Include="Id" />` without `Version=`.

After adding a new package anywhere, add a matching **`<PackageVersion>`** in **`Directory.Packages.props`** or restore will fail.

## Project reference audit (post-refactor checklist)

When you add code in project **A** that uses types from assembly **B**, **A** usually needs an explicit **`<ProjectReference Include="..\B\B.csproj" />`**. Transitive references do **not** expose **B**’s public API to **A**’s compiler.

**Policy:** Test projects must declare every assembly they reference in `using` (add an explicit **ProjectReference**). Do not rely on transitive references for compilation.

Typical gaps we fixed:

| Consumer | Often needs explicit reference to |
|----------|-----------------------------------|
| **ArchLucid.Decisioning** | **KnowledgeGraph** |
| **ArchLucid.AgentRuntime** | **AgentSimulator** |
| **ArchLucid.AgentRuntime.Tests** | **Coordinator**, **ContextIngestion**, **Decisioning**, **KnowledgeGraph** |
| **ArchLucid.Coordinator.Tests** | **AgentSimulator**, **ContextIngestion**, **Decisioning**, **KnowledgeGraph** |
| **ArchLucid.ContextIngestion.Tests** | **ContextIngestion**, **Contracts** (mapper tests) |
| **ArchLucid.Decisioning.Tests** | **Contracts** (for `ManifestDeltaProposal`, `AgentResult`, etc.) |

**Quick audit:** search new `using ArchLucid.*` in a project; if the namespace’s assembly is not referenced by that **.csproj**, add the project reference.

## Decisioning — JSON Schema / options dependency bundle

**ArchLucid.Decisioning** references this set for `SchemaValidationService` and options binding (see **`ArchLucid.Decisioning.csproj`**); versions are pinned only in **`Directory.Packages.props`**:

- **JsonSchema.Net** — runtime JSON Schema validation  
- **Microsoft.Extensions.Configuration** — `IConfiguration` overload for `AddSchemaValidation`  
- **Microsoft.Extensions.DependencyInjection.Abstractions** — `IServiceCollection` extensions  
- **Microsoft.Extensions.Logging** — `SchemaValidationService`  
- **Microsoft.Extensions.Options** + **Microsoft.Extensions.Options.ConfigurationExtensions** — options binding  

Keep these aligned on the same **10.x** line as **`Directory.Packages.props`**.

## Packages that may be unavailable on restricted feeds

There is **no** NuGet package **`Microsoft.Extensions.Configuration.Memory`** — use **`Microsoft.Extensions.Configuration`**, which includes **`AddInMemoryCollection`**. If a feed blocks that package, prefer tests that **mock `IConfiguration`** or use **in-repo test doubles**.

## RC / release gate policy (T1-3)

High-risk CI guards (tenant isolation, mutating-route idempotency, audit matrix, buyer claim drift, pricing placeholder) remain **warn-only** on ordinary PRs inside **`ci.yml`** **`Docs: guards pre-corset`**. They **block** RC and release cuts via **`.github/workflows/rc-release-gate.yml`** (tags `v*-rc*`, branches `release/**`, or manual dispatch).

Policy detail: [`docs/runbooks/RC_RELEASE_GATE.md`](../runbooks/RC_RELEASE_GATE.md). Release checklist: [`docs/library/V1_RELEASE_CHECKLIST.md`](../library/V1_RELEASE_CHECKLIST.md).
