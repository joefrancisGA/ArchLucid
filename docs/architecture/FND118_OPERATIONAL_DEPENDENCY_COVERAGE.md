> **Scope:** Architecture and SecureNow engineering closeout for scoped dependency coverage. Records the delivered behavior and verified fixture scope, not production completeness.

# FND-118 — Scoped dependency completeness and evidence drill-down

The result separates a **recorded relationship** from a **claim about coverage**. For example, an Azure capture can verify a specific private endpoint while leaving DNS and external dependency coverage unknown. Directory or subscription visibility, source freshness, and declared failover semantics are not inferred from capture success.

## Operator surfaces

- `GET /v1/runs/{runId}/operational-dependency-coverage` uses the architecture share gate, sealed-manifest check when applicable, and the exact FND-117 graph anchor.
- `GET /v1/infra-evidence/snapshots/{snapshotId}/operational-dependency-coverage` uses the existing SecureNow authority and commercial-tier authorization, then checks the native inventory header for the exact snapshot and tenant/workspace/project scope before reading material. Readable run citations retain the same seal checks as the existing diagram. Optional `declarationRunId` and `declarationGraphId` must be supplied together and pass their own architecture-share and run-pin checks.
- No query parameters lists available service or component roots. An assessment requires `serviceId`, `environment`, `fromUtc`, and `toUtc`. `dependencyClasses` optionally narrows the assessment to comma-separated FND-117 kinds. Windows are explicit UTC instants and bounded to 366 days. The existing seven-day source freshness expectation applies relative to the requested window's end, not the server clock. No automatic recollection or fallback is performed.
- Both operator workbenches have an on-demand panel. It shows the same service, declared environment, window, class coverage, relationship states, reasons and citations as the JSON. The API builds the Mermaid representation and Markdown export from that same result. Limits of 500 targets, 500 displayed relationships and 30 diagram relationships are visible. Those limits are not successful discovery.

## How to interpret the results

- `verified` describes an attributed observation in the selected window, not completeness for the environment. `inferred` preserves assertions and derivations without promoting them to observed reality. Old or out-of-window observations are `stale`. Unattributed, untimed or conflicting material remains `unknown`.
- Class coverage is separate. The capture adapter reuses existing canonical inventory diagnostics, warning decoding, unknown-resource flags, and supported relationship types. Unsupported types, missing capabilities, materialization errors, permission warnings and unobserved external dependencies remain visible limits. A snapshot-level warning does not identify a specific affected service or dependency class by itself.
- Explicit scoped absence or coverage may be accepted by the evaluator only from a trusted check that covers the same scope, source pin, service, environment, dependency class and full interval and verifies source capability and permissions. The HTTP route does not accept receipts from callers. Without a matching signed collector receipt, missing relationships are unknown. The scoped-check contract has independent positive, negative and conflict tests. Conflicting evidence is retained and does not authorize either conclusion.
- The task does not calculate outage propagation, recommend a change as safe, verify actual use of a failover, or make a global completeness claim. Operational impact modeling belongs to FND-119.

## Mounted verification

The integration test `Fnd118DependencyCoverageSqlIntegrationTests` boots the real API with test-signed JWTs and a disposable SQL catalog. Its synthetic graph and inventory fixtures are written through the existing repository and seed paths. It checks both product routes, the exact native evidence pins, sibling-project and independently denied declaration controls, the SecureNow tier and seal checks, and the distinction between missing dependencies and scoped absence. It compares the response with the Mermaid and Markdown projections.

```bash
dotnet build ArchLucid.Api.Tests/ArchLucid.Api.Tests.csproj -c Release
bash scripts/ci/run_disposable_api_sql_smoke.sh /tmp/fnd118-sql-proof \
  --case ArchLucid.Api.Tests.Fnd118DependencyCoverageSqlIntegrationTests.Both_products_preserve_scoped_coverage_and_native_evidence_through_authenticated_http
```

The two browser cases in `e2e/operational-dependency-coverage.mock.spec.ts` mount the Architecture review and SecureNow drift workbenches against the existing mock API, then compare the displayed coverage and evidence with the rendered diagram and downloaded Markdown. The browser fixture does not replace the SQL-backed authorization test.

```bash
cd archlucid-ui
npm run typecheck
npm run test:e2e:mock:functional -- e2e/operational-dependency-coverage.mock.spec.ts
```

For this verification pass, use the [SQL, OpenAPI, UI typecheck and generated-client run](https://github.com/joefrancisGA/ArchLucid/actions/runs/47160640276) and the [workbench browser run](https://github.com/joefrancisGA/ArchLucid/actions/runs/47161962999). A queued run or a skipped test is not evidence of a pass. Keep production collection and any trusted negative receipt integration outside this verification scope.

## Delivered scope closeout

The scoped read-only assessment shipped in [#8511](https://github.com/joefrancisGA/ArchLucid/pull/8511). The mounted regression and corrected share fixture shipped in [#9085](https://github.com/joefrancisGA/ArchLucid/pull/9085) and [#9104](https://github.com/joefrancisGA/ArchLucid/pull/9104).

On December 4, 2026, the named `Both_products_preserve_scoped_coverage_and_native_evidence_through_authenticated_http` case ran locally against disposable SQL Server on [verification revision `a7399f2b`](https://github.com/joefrancisGA/ArchLucid/commit/a7399f2b08563d98c07a864162aa5ac9a1b5bfbd): **1 passed, 0 failed, 0 skipped**. It exercised authenticated requests against both product routes, exact native evidence, and the scoped authorization, entitlement, declaration and seal controls documented above. This is mounted synthetic evidence, not a hosted or release-candidate receipt.

Only the delivered scope is closed. Representative production collection, trusted scoped negative receipts, and surfaces not exercised by the retained fixtures remain unverified. The result does not establish global dependency completeness or resolve FND-119 operational impact modeling.


## Scoped DNS configuration observer handoff

The ordinary SecureNow inventory coverage report can consume one signed DNS configuration receipt for a known application and exact inventory version, scope, environment and interval (at most 15 minutes). The independent observer must verify permissions and cover all resolver paths for that service over the whole requested interval. Successful inventory or a point-in-time lookup does not qualify. Partial inventory, stale receipts, and unsigned, incomplete or conflicting evidence cannot establish scoped absence. The existing assessor supplies the evidence digest to its coverage, diagram and report projections. The Architecture and counterfactual routes do not acquire this new evidence.

This is an opt-in consumer, not an Azure collector or a rollout. Configure an absolute read-only spool root under `SecureNow:OperationalDnsCoverageEvidence:SpoolRoot` and independently enable the feature and exact `Scopes:{tenant:N}:{workspace:N}:{project:N}`. Use a purpose-specific P-256 key (set `KeyId` and `PublicKeyBase64` in the exact scope). The existing signed envelope holds a `SchemaVersion` 1 `OperationalDnsCoverageAttestation` of purpose `archlucid.securenow.operational-dns-coverage`. Publish it at `{tenant:N}/{workspace:N}/{project:N}/{snapshot:N}.dns-coverage.json` only after its interval ends. The source is not provisioned by this change.

### Mounted DNS receipt regression

[OperationalDnsCoverageHttpTests](../../ArchLucid.Api.Tests/InfraEvidence/OperationalDnsCoverageHttpTests.cs) uses a locally signed bearer token, in-memory inventory fixtures, and an ephemeral signer and spool. It exercises the mounted SecureNow snapshot coverage route and checks that a valid signed receipt produces scoped DNS absence with the exact signed evidence digest. Missing or expired receipts, incomplete resolver-path coverage, and partial inventory still return unknown. The case asserts the report and diagram agree with the coverage result and that DNS evidence does not establish absence for Identity. This is synthetic product-route evidence, not proof of a deployed or independently operated production collector.

```bash
dotnet test ArchLucid.Api.Tests/ArchLucid.Api.Tests.csproj -c Release --filter FullyQualifiedName~OperationalDnsCoverageHttpTests
```
