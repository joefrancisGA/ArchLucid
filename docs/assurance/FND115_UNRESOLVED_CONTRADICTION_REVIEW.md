> **Scope:** Scoped report and human-review handoff for unresolved normalized evidence conflicts. It does not establish exposure, convert judgment into proof, or activate live collection.

# FND-115 — unresolved contradiction review

The workflow runs the FND-114 reconciler and projects an inconclusive or not-testable dispute only when both sides agree on scope, resource, property, semantics, plane and applicable time. It preserves the actual alternatives, sources, provenance, time intervals, original evidence references and lineage. Severity and business materiality affect queue order only. No probabilities or affirmative/negative exposure verdict are generated.

The shared report carries a neutral API/UI view model, a diagram annotation that is not a graph edge, an export notice, and an advisory checklist finding. Authority callers can insert the note into a still-building, matching snapshot and mark its coverage incomplete. This attachment cannot mutate a sealed or completed snapshot and does not add a decision-grade finding. Product-specific mounted screens and existing export/diagram producers must explicitly consume these projections. This change does not claim those integration points are active.

For a material case in a current workflow with an authorized evidence pin, FND-106's scoped engineering repository stores the queue item and links the assessment and evidence artifact. It can send the existing opaque case-ID/severity outbox record. The scope and artifact pin come from an authorized caller, not from public input. Historical reports do not create queue entries through the workflow. The demo repository remains a no-op.

An authenticated project reviewer can use the existing engineering review action. For an evidence contradiction, `expert_judgment` and `unresolved` both require a rationale and a cited assessment already linked to that exact tenant/workspace/project case. The repository checks the linkage within the locked review transaction. The existing review event field `proofAssessmentId` carries the citation for these two codes. It is not copied into the case proof fields and does not represent deterministic proof. Both codes keep the case triaged. Neither can record a verified coverage gain or close the factual conflict. The existing append-only review and transactional outbox paths are reused. No new route, schema, public collector, or notification dispatch is added.

Focused fixtures exercise priority independence, unverified probes, adverse and favorable conclusion holds, scope mismatches, historical boundaries, and reviewed-but-unresolved cases. Mounted product UI, diagram rendering and exports still require integration verification.

## Verified backend closeout

[#8477](https://github.com/joefrancisGA/ArchLucid/pull/8477) delivered the scoped report, queue handoff and review policy. Its recorded analyzer-enabled Application and Host Composition Release builds succeeded, with 78 focused tests passing on revision `9abc6260f6f5c4846667e5c7d085949abc1242d8`.

[#9080](https://github.com/joefrancisGA/ArchLucid/pull/9080) retained the disposable SQL regression. The [hosted focused run](https://github.com/joefrancisGA/ArchLucid/actions/runs/47155284753/job/144427503798) verified one passing test and zero skips on revision `9813d9410990cad77c2d3e8eed9ae0dd45817cbc`. Only a citation linked to the exact scoped case was accepted. Blank rationale, another case, another project, and an attempt to promote the disposition to verified support were rejected. The accepted `expert_judgment` and `unresolved` entries preserved the reviewer, citation and rationale in append-only history. The case remained triaged with no deterministic proof, impact revalidation or verified coverage gain.

At master revision `8ba21b5f55d63228c1511f156f9c61e31add637f` the retained test blob matches the tested source. The repository, review policy and SQL used by that case did not change between the product source used by the proof and this closeout revision. This closes the delivered backend slice only. It does not claim mounted product route or browser coverage, live customer adjudication, production notifications, or that diagrams and exports consume the projection.

## Recorded conflict guidance

Architecture review findings and SecureNow's existing reports use the same advisory coverage presentation. SecureNow Changes & Drift can read the existing scoped report on demand for the selected snapshot. A report or resource coverage artifact bound to a different snapshot is rejected by that panel. A failed read does not establish coverage. The panel does not launch analysis or submit a review. The SecureNow diagram workbench presents the same guidance alongside its recorded coverage rows, without adding topology edges. Architecture's coverage export formatter carries the same unresolved guidance even if the overall coverage state is marked complete. The SecureNow JSON report still carries its existing coverage reason and artifact reference.

The current mounted coverage projection carries a resource/property conflict marker and an artifact pin. It does not carry the two independently attributable observation receipts or a case link matched to this exact assessment and evidence artifact. This presentation does not infer those missing fields, open a review case, expose the internal case list, add a decision-grade finding, or treat a conflict row as zero findings. The remaining work is to bind the verified alternative-level evidence and authorized review case to the same mounted report, then exercise the real product HTTP, browser, and export paths before closing FND-115.

## Architecture review disclosure and report

The scoped Architecture review can display both recorded observations and their source, evidence reference, and provenance in **Finding coverage and curation**. Its plain-text download uses the same scoped projection and carries the same no-conclusion qualification and read-only next step. The view does not choose a winning assertion or change the stored checklist, score, review status, or seal.

The buyer summary remains unchanged. On the deferred findings surface, a recorded unresolved conflict can hydrate only the structured contradiction rows from the existing authenticated run-detail endpoint, with the run ID and project checked against the loaded review and effective scope. Missing or denied detail and older notes without structured references do not imply resolution. The mounted React regression uses a synthetic scoped detail. This does not verify live generation, SecureNow rendering, diagram integration, or customer adjudication.

## Mounted surface audit

The earlier recorded-guidance section describes the initial projection. The later Architecture review and SecureNow citation work, plus [#9197](https://github.com/joefrancisGA/ArchLucid/pull/9197), change which evidence is visible without changing its authority.

| Surface | What the selected Azure Storage conflict retains | What remains unverified |
| --- | --- | --- |
| Architecture review and plain-text download | The scoped finding projection carries competing values, each source, evidence reference and provenance. The text report uses the same data and explicitly withholds a conclusion. [Architecture citation integration](https://github.com/joefrancisGA/ArchLucid/pull/9144) | This does not prove generation and retrieval on a deployed workbench or a matching personal review-case link. |
| Architecture topology | Run-detail embedded graph and `/insights/evidence-graph` mount `ArchitectureGraphContradictionAside` with scoped alternatives from `loadRunDetailGraphContradiction` / `useRunDetailGraphContradictionAlternatives` (authorized run + graph snapshot on embedded view). | Deployed workbench browser walk; nested architecture desk graph inherits the same evidence-graph client path when `runId` is bound. |
| SecureNow drift, diagram companion, and structured report | The current snapshot projection can carry both exact property row IDs for the same recorded capture on the supported Azure Storage dimension. The diagram companion and report show advisory coverage, not effective exposure. [SecureNow citation integration](https://github.com/joefrancisGA/ArchLucid/pull/9149) | The desktop report/diagram regression is component-level. It does not establish independently attributable alternative observations or a browser-verified export on a deployed workbench. |
| Authorized engineering case link | `GET /v1/runs/{runId}/findings/{findingId}/evidence-contradiction/engineering-case-link` resolves the `evidenceContradiction.retainedPin.v1` projection server-side and calls [ReadRetainedReviewAsync](../../ArchLucid.Application/InfraEvidence/EvidenceContradictions/EvidenceContradictionWorkflow.cs). Architecture **Finding coverage and curation** passes `runId` into `EvidenceContradictionReviewMount`, which loads the impacts link for **AdminAuthority** only when the API returns a retained pin match. Authority findings stage [plans and applies](../../ArchLucid.Application/Runs/Orchestration/Pipeline/Stages/AuthorityPipelineFindingsStage.cs) queued `AssessAndRetain` work from the held-check ledger before checklist emit. The configured diagnostic sample uses only `AnalysisExecution:EvidenceContradictionRetentionSampleRunId`. The old material-run list cannot manufacture observations. | Live dual-source reconciliation producers on every authority run are not wired; Azure capture-only checklist notes stay observation-only without a retained pin. Deployed workbench browser walk remains open. |

The wrong-selected-artifact control in #9197 reproduced stale resource rows and their verdict before the change. The fix withholds both until the resource artifact matches, while the matching regression keeps the same unresolved conflict visible. All 16 focused component/parser cases in that change passed. The open topology and authorized-case mounts, and a real workbench walk across them, are separate. The row remains open; no factual adjudication or customer-facing verification is claimed.

## Partial UI mount slice (engineering — not row closure)

**Status:** Shared `EvidenceContradictionReviewMount` (with optional authorized engineering case impacts link when `runId` and `findingId` are supplied), scoped selection from authenticated run-detail checklist rows, Architecture review deferred findings dual pane, coverage checklist rows, and SecureNow diagram workbench companion — all advisory and without topology edges.

**Focused UI regressions:** `select-scoped-evidence-contradiction-reviews.test.ts`, `ArchitectureFindingsDualPane.test.tsx`, `InfraDiagramUnresolvedContradictionReport.test.tsx`.

**Still open before FND-115 closeout:** live workbench/browser and export walks on deployed environments, automatic material retention on all authority runs (beyond configured run IDs and staging publisher), and customer adjudication. Verified backend closeout above is unchanged.

**Topology annotation (engineering mounted on master):** `ArchitectureGraphContradictionAside` on embedded run-detail graphs and `/insights/evidence-graph` via `loadRunDetailGraphContradiction` / `useRunDetailGraphContradictionAlternatives` — advisory alternatives only, not graph edges. Deployed browser verification remains open.

## Disposable staging publisher proof

The staging fixture publishes two separately attributed synthetic observations through the existing reconciliation and artifact workflow. It writes the exact assessment, artifact, scope, fingerprint and retained digest to a disposable store, then reopens the store and verifies both observations. Substituting another artifact withholds the review and case link. A denied engineering policy verdict leaves the unresolved observations visible without a case ID or link. A permitted verdict resolves only the exact linked engineering case.

This publisher exists only in the test assembly. It exercises real local artifact persistence, with modeled access decisions and case lookup. It is not a deployed authorization stack or a customer observation producer. It does not register an ingestion endpoint, expose production case links, or close FND-115.


## Authority retention admission

The Authority findings stage can queue material conflict candidates from a server-owned typed observation adapter without a run allowlist. The inputs must match the exact current run and canonical context pin and carry separate verified observed sources and receipts with conflicting values applicable at the same instant. The existing reconciler still decides whether a dispute is unresolved. Capture-only notes remain advisory and do not create material evidence or engineering cases. This admission path is available to authorized producers; it does not register a deployed independent collector or certify a deployed workbench.

### Preflight for a comparable storage configuration version

Run this from an authenticated Azure CLI shell with read access to the nominated disposable account in public Azure. No deployment or FND-115 feature flag is needed.

```sh
python3 scripts/assurance/fnd115_storage_version_preflight.py \
  --disposable-account-id "/subscriptions/<subscription-guid>/resourceGroups/<group>/providers/Microsoft.Storage/storageAccounts/<account>"
```

The preflight takes a direct ARM read, one exact-account Resource Graph query, and a second direct ARM read. Both ARM observations must agree on the property and strong ETag. The Graph row must show the same explicit Boolean and its own matching strong ETag, with all reads completed in one 30-second window. ARM is never used to fill in a missing Graph value or tag. Neither equal Booleans nor a derived hash of the response substitutes for a provider version. If an ETag is absent, unequal or ambiguous, preserve the abstention reason rather than trying a production account or dropping the version guard.

Exit 0 (`candidate-match`) is feasibility evidence only. [Azure Resource Graph indexes asynchronously](https://learn.microsoft.com/en-us/azure/governance/resource-graph/overview), and the [Storage Accounts Get Properties contract](https://learn.microsoft.com/en-us/rest/api/storagerp/storage-accounts/get-properties?view=rest-storagerp-2025-08-01) does not guarantee a cross-source storage ETag. Exit 2 (`abstain`) means the two reads were not a usable candidate. No path signs or publishes a receipt, changes the account, or opens a case. Even a candidate still requires independently provisioned publishers and verification that each tag denotes the same storage configuration before enabling the staging adapter.

### Mounted Authority retention regression

`EvidenceContradictionRetentionHttpTests` resolves the real Authority findings stage in the API test host and reads its resulting checklist through the mounted, JWT-authenticated case-link route. A test-only typed source supplies two independently attributed synthetic observations. Duplicate delivery for the same run and evidence context retains one advisory finding, one local evidence artifact and one engineering repository observation. A stale observation, a mismatched run or evidence artifact, and a shared receipt retain nothing. The reader sees no case ID or impacts path, while a reviewer resolves only the exact retained case.

The prior controller was absent from the product capability map, so the mounted route failed closed before reaching the controller. The route now has the same governance classification as neighboring findings routes, with tenant, share, and reviewer policies unchanged.

The fixture uses local artifact storage and substitutes the observation producer, run and findings inputs, and engineering repository. The mounted host replaces `Core.Persistence.Ports.IFindingsOrchestrator` so `AuthorityPipelineFindingsStage` exercises the mock snapshot (not the real engine stack). This exercises admission, reconciliation, retention, and HTTP read authorization. It does not prove deployed ingestion, SQL case durability or deduplication, or the browser and export paths. Hosted FND-061 evidence: [workflow run 47724274211](https://github.com/joefrancisGA/ArchLucid/actions/runs/47724274211) (all five theory variants **Passed**).

### Staging pilot receipt adapter

The Authority API can opt in only under the `Staging` host environment and `Authority:StagingStorageObservation:Enabled`. Nominate one run (`RunId`), canonical resource GUID (`CloudResourceId`), full storage account ARM ID (`AzureResourceId`) and verified extractor ZIP digest (`GraphPackageSha256`). Configuration lives on the host, not in request input. Restart to register the pilot. Without the opt-in, the baseline authority registry and API behavior are unchanged. The pilot neither calls Azure nor exposes an ingestion endpoint.

Under that section, configure `ResourceGraph` and `ArmReadback` individually with `Enabled`, an absolute `SpoolRoot`, and `Scopes:{tenantN}:{workspaceN}:{projectN}` with `Enabled`, `KeyId`, and `PublicKeyBase64`. Provision separate signing identities and distinct P-256 keys for the two purposes. Each emits the signed envelope already used by the operational evidence spool, under `{tenantN}/{workspaceN}/{projectN}/{snapshotN}.storage-arg.json` or `{tenantN}/{workspaceN}/{projectN}/{snapshotN}.storage-arm.json`. The payload contract is `StagingStorageObservationReceipt`. Bind both signed receipts to the server's run, context snapshot, exact account, context fingerprint, and evidence artifact. The Graph receipt must identify the exact nominated package and explicitly say `AzureResourceGraph`, not ARM fallback. The direct receipt must say `AzureResourceManagerDirect` and must not claim a Graph package.

Emit a receipt only for a verified, complete, permissioned read of the property. Both sources must substantiate the same configuration version and overlapping applicability. Do not stamp an arbitrary common version, promote capture warnings to evidence, or make an observing window look current. The adapter requires a live overlap, observations at most 30 seconds apart and each validity interval at most two minutes. If either collector cannot substantiate lineage or a comparable configuration version, abstain. A controlled discrepancy may be tested with separately signed staging fixtures. No live configuration change or public-access enablement is needed to test the disagreement path.
