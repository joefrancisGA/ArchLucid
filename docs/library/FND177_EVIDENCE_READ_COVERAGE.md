> **Scope:** Contributor-reference — FND-177 first evidence-read coverage tracking. Not a buyer or operator document.

# FND-177 first evidence-read coverage slice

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

The combined [FND-061 evidence authorization workflow](../../.github/workflows/fnd061-evidence-authorization.yml) now includes `EvidenceContradictionCaseLinkControllerShareAccessTests`, engineering case-link query regressions, retention applier regressions, and `EvidenceContradictionRetentionWorkPlannerTests` alongside the existing cohort. Full merge-gate restoration for the original FND-061 named requirement remains owner-gated until hosted evidence review completes; this slice expands executable CI coverage only.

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
