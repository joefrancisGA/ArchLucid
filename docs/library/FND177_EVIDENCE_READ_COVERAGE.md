> **Scope:** Contributor-reference — FND-177 first evidence-read coverage tracking. Not a buyer or operator document.

# FND-177 first evidence-read coverage slice

**Engineering status (2026-12-07):** Census closeout and FND-061 filter expansion are **closed** for delivered engineering scope. Active **FND-061** / **FND-177** owner remainder only: [G-OPS-23](../../docs/go-to-market/GTM_BACKLOG.md#engineering-adjacent-items-requiring-owner--human-execution) (hosted green FND-061 on the chosen revision) and [G-OPS-24](../../docs/go-to-market/GTM_BACKLOG.md#engineering-adjacent-items-requiring-owner--human-execution) (restore required check `FND-061 authorization-before-evidence`). Do not reopen Cursor engineering batches without a confirmed bypass or explicit owner authorization.

FND-061 remains closed at its delivered scope. The 51-action [FND-061 audit refresh](https://github.com/joefrancisGA/ArchLucid/pull/8748) did not census all routes and background work.

| Boundary | First-pass disposition | Remaining evidence |
| --- | --- | --- |
| Architecture identity detail (warm sealed manifest) | The architecture share gate denies a revoked reader before identity hydration, committed run binding, or access to the still-warm scoped manifest. [Controller regression](../../ArchLucid.Api.Tests/ArchitectureIdentityWarmManifestShareAccessTests.cs) uses the real share gate, repository decorator, and in-process Hybrid cache. Regranting without another backing read confirms the cache was not evicted. | Focused local Release harness with a synthetic share decision and manifest source. Hosted HTTP, SQL, Redis L2, and live share-store revocation are outside this result. |
| Recurring review schedule worker | Enter the persisted tenant, workspace and project scope. Bind the returned source run to all three identifiers and the scheduled run ID before the sealed pin check or linked request lookup. The wrong-project control verifies neither the pin gate nor the request repository is invoked. | Hosted schedule enumeration and leases are outside this slice. |
| Queued replay source binding | The existing Worker requires the source header returned by the scoped repository to match the trusted job scope before calling the prepared replay service. A [synthetic wrong-project header](../../ArchLucid.Application.Tests/Runs/Async/ArchitectureRunAsyncOperationHostedServiceTests.cs) with the correct run, tenant, and workspace never reaches replay execution. The Worker marks the in-scope prepared run failed and releases its registration. The matching-project control calls the replay service once. | Focused local Release check on `73f1c4160893` plus the test change. This covers dispatch through the existing guard, not hosted queue leasing, SQL, or actor/share revocation after enqueue. |
| Finalized findings CSV | Keep the existing route and seal guards. Assert the scoped run and snapshot IDs before materializing the canonical findings or enriching tracking. The wrong-project control reaches neither the snapshot repository nor the tracking reader. | Other download and cache surfaces are not certified by this change. |
| Post-commit DecisionEngine V2 node materialization | The worker compares trusted drain scope to the leased job before reading a committed run or manifest. The focused worker tests verify that another workspace or project performs no protected read and no materialization, while the exact scope reads the bound manifest and dispatches once. | This verifies one deferred work type, not every outbox path or hosted lease. |
| SecureNow durable analysis recovery | Re-read the immutable admission under the active project before checkpoint access or inventory reads. A delivered scope, pinned input or claimed completion cannot substitute for the stored admission. | This covers the resume boundary, not a census of all hosted worker paths. |
| Persisted AWS/GCP inventory package download | The existing ReadAuthority boundary supplies the current project scope, provider and package ID. The first payload query binds tenant, workspace, project, provider and package ID in the same statement that selects package bytes. Audit and response occur only after an in-scope row was returned. | The focused test locks the current query shape. It does not execute hosted HTTP, provider access, or SQL Server. |
| Shared caches | The starting evidence is the warm draft cases in [#8748](https://github.com/joefrancisGA/ArchLucid/pull/8748) and the findings, replay and download case in [#8749](https://github.com/joefrancisGA/ArchLucid/pull/8749). | Inventory cache-first paths outside the reviewed set and record evidence at the exact revision. |
| Aggregate run explanation (HTTP warm cache) | The real run/share gate precedes detail hydration and the scope-and-row-version-keyed summary cache. A same-scope second request hits the in-process Hybrid cache; a different project or revoked share returns 404 with no detail hydration or summary-cache lookup. | This is one controller boundary, not hosted HTTP, SQL, Redis L2 or coverage of other summary consumers. |
| Evidence contradiction engineering case link (HTTP) | Run/share gate on the controller precedes run detail hydration and `EvidenceContradictionEngineeringCaseLinkQuery`. The application query binds tenant, workspace, and project to `RunRecord` before reading checklist pins or calling `ReadRetainedReviewAsync`. Focused wrong-project control on the query withholds without a matched case. Controller unit tests assert share denial, seal conflict, and admin-flag ordering before `TryGetAsync`. | Hosted HTTP, SQL, and live share revocation are not certified by the controller tests alone. |
| Retrieval indexing outbox processor | Trusted drain scope must match the outbox entry before dequeue side effects. Run header and manifest anchors must bind to the job scope before cache-backed indexing reads. [RetrievalIndexingOutboxAuthorizationTests](../../ArchLucid.Host.Composition.Tests/Coordination/RetrievalIndexingOutboxAuthorizationTests.cs) deny foreign tenant, workspace, project, run, manifest, and anchor mismatches before protected reads. | Hosted lease timing and SQL integration remain outside this slice. |
| Post-commit projection outbox | Same recoverable-outbox scope binding model as other deferred processors; [PostCommitProjectionOutboxAuthorizationTests](../../ArchLucid.Host.Composition.Tests/Coordination/PostCommitProjectionOutboxAuthorizationTests.cs) cover wrong-scope denial before protected reads. | Not every other outbox path or hosted lease. |
| Value Report DOCX poll (warm distributed cache) | The controller passes the active tenant/workspace/project key, and the queue checks the stored scope before returning status, filenames, failures or bytes. A completed owner poll remains available across refused same-tenant, wrong-project and wrong-workspace polls. Cache state with no verifiable owner is indistinguishable from missing. A signed-in HTTP regression exercises two operator JWTs that differ in project scope and verifies a positive download for each project. | In-memory HTTP and synthetic peer-cache tests. No hosted Redis, SQL, or live authorization-configuration proof. |
| Run export blob push outbox | Requester binding and scoped run verification before blob push; [RunExportBlobPushRequesterAuthorizationTests](../../ArchLucid.Host.Composition.Tests/Coordination/RunExportBlobPushRequesterAuthorizationTests.cs). | Does not certify every export surface. |
| Authority pipeline work outbox processor | Trusted drain scope must match the outbox entry before dequeue side effects. Run header binding rejects tenant, workspace, project, run, and archived mismatches before orchestration or protected reads. Stale JSON project IDs are overwritten from authoritative run scope before ingestion. | Focused tests in `AuthorityPipelineWorkProcessorTests`; not every other outbox path or hosted lease. |
| Deferred and recurring services | Recurrence, retrieval indexing, projection, export blob push, and authority pipeline work are sampled. | Remaining scheduled or queue consumers without a documented row; inventory shared-cache paths. |

The combined [FND-061 evidence authorization workflow](../../.github/workflows/fnd061-evidence-authorization.yml) now includes `EvidenceContradictionCaseLinkControllerShareAccessTests`, engineering case-link query regressions, retention applier regressions, and `EvidenceContradictionRetentionWorkPlannerTests` alongside the existing cohort. Merge-gate restoration is **GTM-only** (**G-OPS-23** then **G-OPS-24**); this document records engineering regressions and optional hosted pins only.

## FND-061 workflow filter expansion — hosted closure (2026-12)

| Change | PR | Master |
| --- | --- | --- |
| Value Report warm-cache DOCX regression added to the FND-061 `dotnet test` filter | [#9783](https://github.com/joefrancisGA/ArchLucid/pull/9783) | `90046eea` |
| Contradiction retention mounted tests mock `Core.Persistence.Ports.IFindingsOrchestrator` (not the legacy compatibility interface) | [#9800](https://github.com/joefrancisGA/ArchLucid/pull/9800) | `001b008486` |
| `IFindingsOrchestrator` alias disambiguation under `ArchLucid.Api.Tests` global usings | [#9812](https://github.com/joefrancisGA/ArchLucid/pull/9812), [#9819](https://github.com/joefrancisGA/ArchLucid/pull/9819) | `e922f3e703` |
| Remove duplicate alias (CS1537) after the merges above | [#9821](https://github.com/joefrancisGA/ArchLucid/pull/9821) | `e31685e889` |

**Hosted FND-061 (full filter, named console output):** workflow run [47724274211](https://github.com/joefrancisGA/ArchLucid/actions/runs/47724274211) on head `d69dff3af8` (same `EvidenceContradictionRetentionHttpTests` tree as master `e31685e889`). Job `FND-061 authorization-before-evidence` succeeded; logs include **Passed** for `ValueReportControllerIntegrationTests.Get_job_docx_only_returns_a_warm_cached_report_to_its_project` and all five `EvidenceContradictionRetentionHttpTests` theory variants (`exact`, `stale`, `wrong-run`, `wrong-artifact`, `same-receipt`). Earlier PR run [47721573358](https://github.com/joefrancisGA/ArchLucid/actions/runs/47721573358) (#9812) recorded the same named passes before the CS1537 dedupe.

**Local Release check (master `e31685e889`):** `AuthorizationTests.proj` Release build, then `dotnet test` with the Value Report exact name plus `FullyQualifiedName~EvidenceContradictionRetentionHttpTests` — 6/6 passed; `DecisioningCompatibilityStubDiRegistrationGuardRegressionTests` — 5/5 passed.

## FND-177 warm-cache HTTP cohort in FND-061 (2026-12)

The FND-061 workflow filter now also runs existing controller regressions for:

| Boundary | Test class | FND-061 selector |
| --- | --- | --- |
| Architecture identity detail (warm sealed manifest) | `ArchitectureIdentityWarmManifestShareAccessTests` | `FullyQualifiedName~ArchitectureIdentityWarmManifestShareAccessTests` |
| Aggregate run explanation (warm summary cache) | `ExplanationControllerShareAccessTests` | `FullyQualifiedName~ExplanationControllerShareAccessTests` |

These reuse shipped tests only (no new product behavior). **Hosted FND-061:** workflow run [47728498240](https://github.com/joefrancisGA/ArchLucid/actions/runs/47728498240) on [#9838](https://github.com/joefrancisGA/ArchLucid/pull/9838) (`a0533d4102` on `master`) — job `FND-061 authorization-before-evidence` succeeded; logs include **Passed** for `Revoked_reader_cannot_hydrate_identity_or_access_the_warm_manifest` and all `ExplanationControllerShareAccessTests` cases (17/17 in the focused local filter; full FND-061 cohort 595+ tests).

## FND-177 finalized findings CSV cohort in FND-061

The FND-061 **Application.Tests** filter now includes [RunFindingsQueryServiceExportTests](../../ArchLucid.Application.Tests/Runs/Query/RunFindingsQueryServiceExportTests.cs) (`FullyQualifiedName~RunFindingsQueryServiceExportTests`). The wrong-project / seal-mismatch theory and the uncommitted-run **409** guard reuse existing regressions only; hosted HTTP and SQL are outside this cohort.

| Boundary | Test class | FND-061 selector |
| --- | --- | --- |
| Finalized findings CSV (scoped export) | `RunFindingsQueryServiceExportTests` | `FullyQualifiedName~RunFindingsQueryServiceExportTests` |

**Local Release check (`master` `3e75bf8d54`, #9871/#9874 on trunk):** `AuthorizationTests.proj` Release build, then the full FND-061 **Application.Tests** filter — **124/124 passed**, including **4/4** for `RunFindingsQueryServiceExportTests` (`Scoped_committed_snapshot_is_exported_only_for_the_exact_run` theory cases and `ExportRunFindingsCsvAsync_returns_conflict_when_run_not_committed`).

**Hosted FND-061 (findings CSV filter):** [#9874](https://github.com/joefrancisGA/ArchLucid/pull/9874) run [47741169970](https://github.com/joefrancisGA/ArchLucid/actions/runs/47741169970) ended **cancelled** (runner backlog). [#9871](https://github.com/joefrancisGA/ArchLucid/pull/9871) run [47738176921](https://github.com/joefrancisGA/ArchLucid/actions/runs/47738176921) remained **queued** at last check. A green hosted job on current `master` should still show **Passed** for all four export cases inside `FND-061 authorization-before-evidence`. Owner **workflow_dispatch** on `master` from Actions when the queue drains (cloud-agent tokens cannot dispatch).

## Aggregate run explanation warm-cache verification

[ExplanationControllerShareAccessTests](../../ArchLucid.Api.Tests/ExplanationControllerShareAccessTests.cs)
combines the existing controller, run/share gate, in-memory run repository, summary
decorator and in-process Hybrid cache. The fixtures substitute the share decision,
run detail and summary generation to prove the authorization and cache order
without a provider call. Both cases use a real cache hit before checking the
wrong-project or revoked-share result. The wrong-project case holds the tenant,
workspace, actor and requested run constant.

Locally, a focused Release build and test run compiled this test class against
prebuilt product assemblies and reported 16 passes, zero failures and zero skips.
The relevant executed production source was checked against the pinned
`73f1c41608939bf3ae85617e32921c0be243a0b6` base. This did not build the full
API test project or execute a hosted check. No runtime code, cache key, or merge
requirement changed.

A separate scoped Release rerun at the same base passed all 16 cases, including
both warm-cache denial variants. Source review confirmed that the controller
checks the scoped run and share before detail hydration. The two authorized
requests made two cache lookups but only one generation. The denial branches
made neither a detail read nor a cache lookup. The share decision is synthetic,
so this does not attest live share revocation or Redis L2. The existing merge
requirement is unchanged.

## Evidence contradiction engineering case link verification

[EvidenceContradictionCaseLinkControllerShareAccessTests](../../ArchLucid.Api.Tests/EvidenceContradictionCaseLinkControllerShareAccessTests.cs)
substitutes the share gate, authority query, manifest hash service, admin authorization decision, and case-link query.
The fixtures prove validation and share denial occur before any run hydration or `TryGetAsync`, that a seal
hash conflict returns 409 without invoking the case-link query, and that `AdminAuthority` success or failure
selects the engineering-case reader flag passed into the application query. Wrong-project withholding on
`EvidenceContradictionEngineeringCaseLinkQuery` remains in application tests; this class covers the HTTP
controller boundary only.

## FND-177 census closeout slice (2026-12)

Engineering closeout for the remaining census rows in
[FND177_EVIDENCE_READ_COVERAGE_CENSUS.md](FND177_EVIDENCE_READ_COVERAGE_CENSUS.md):

| Boundary | First-pass disposition | Remaining evidence |
| --- | --- | --- |
| Findings list + CSV export (HTTP share denial) | `RunQueryControllerTests` denies restricted share for `list-findings` and `export-csv` before findings query or audit. Application export scope binding remains in `RunFindingsQueryServiceExportTests`. | Hosted HTTP and live share revocation are outside the controller unit cohort. |
| Azure / AWS / GCP inventory package download | Controller out-of-scope package IDs return 404 with no audit. Payload SQL binds tenant, workspace, project, provider (cloud) and package ID before selecting bytes (`AzureExtractorPackageRepositoryCore`, `CloudInventoryExtractorPackageRepositoryCore`). | Focused local Release harness; no hosted SQL Server proof in this slice. |
| Redis graph projection invalidation | Subscriber evicts a scope-keyed projection cache entry only; poison JSON is ignored; foreign-project keys differ. | Does not hydrate evidence; Redis trust perimeter is infrastructure, not an operator share gate. |
| Stripe / ITSM inbound webhooks | Censused as signature/secret actor paths with ledger or correlation tenant binding; not architecture-share evidence readers. | Existing billing/ITSM suites remain outside the FND-061 share filter unless a hydration bypass is confirmed. |
| Warm catalog replenish + migration retrieval drainer | System-plane catalog provisioning (no evidence hydration). Migration drainer reuses `RetrievalIndexingOutboxAuthorizationTests`. | **G-OPS-23** / **G-OPS-24** only (hosted sign-off + merge gate). |

The FND-061 workflow filter now also selects `AzureExtractorPackageDownloadAuthorizationTests`,
`CloudInventoryExtractorPackageDownloadAuthorizationTests`,
`AzureExtractorPackageDownloadSqlShapeTests`, the Cloud inventory download SQL shape method,
`GraphProjectionCacheInvalidationEvictionKeyTests`, and the serializer poison-JSON case.

**Local Release check (`master` `3e75bf8d54`, post [#9879](https://github.com/joefrancisGA/ArchLucid/pull/9879)):** `AuthorizationTests.proj` Release build, then the FND-061 **Persistence**, **Api**, **KnowledgeGraph**, and **Application** filters aligned with [fnd061-evidence-authorization.yml](../../.github/workflows/fnd061-evidence-authorization.yml) — **27/27** Persistence (package SQL shape + draft warm bypass + existing cohort), **6/6** Api package-download authorization, **6/6** KnowledgeGraph warm projection + Redis invalidation serializer/eviction, **124/124** Application (includes findings export **4/4**). Scoped to in-memory/unit cohorts; no hosted SQL Server, Redis, or live share revocation.

**Hosted FND-061 (expanded census filter):** [#9879](https://github.com/joefrancisGA/ArchLucid/pull/9879) PR run [47742916784](https://github.com/joefrancisGA/ArchLucid/actions/runs/47742916784) was **queued** at merge (same runner backlog as [#9874](https://github.com/joefrancisGA/ArchLucid/actions/runs/47741169970) **cancelled**). Warm-cache and retention slices remain pinned on earlier green runs ([47728498240](https://github.com/joefrancisGA/ArchLucid/actions/runs/47728498240), [47724274211](https://github.com/joefrancisGA/ArchLucid/actions/runs/47724274211)). Pin package-download and invalidation **Passed** lines here after the first green full-filter job on current `master`.

