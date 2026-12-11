# FND-207 engineering closeout — shared sponsor-report revision authorization

**Status:** Engineering **closed** for the pinned per-run sponsor-report delivery path (2026-12-10).

**Disposition:** Concrete gap on that path, corrected by reusing the live architecture-share gate. Project-wide sponsor aggregates are a different surface and stay unchanged.

## Traced path

`GET /v1/pilots/runs/{runId}/sponsor-review-packet` builds the sponsor packet from the committed run. The same pilot guard also fronts the proof-pack zip, first-value report, sponsor one-pager PDF, and the record-send / preliminary-share actions. `GET /v1/architecture/run/{runId}/export/summary` is the sponsor one-pager Markdown download.

## Revision selection

The packet builder requires a committed run and then reads that run's golden manifest (`SponsorReviewPacketBuilder`). The sealed-manifest hash check uses the same manifest. That committed manifest is the pinned revision. A later review is a different run id, not a silent swap of this revision.

## Authorization source

Delivery is still behind project `ReadAuthority`. The additional source for a restricted architecture is the current `ArchitectureShares` row, read by `ArchitectureShareAccessService.EvaluateAsync` through `IArchitectureShareAccessGate.EnsureRunReadAllowedAsync`.

Before this change, the pilot guard and the sponsor-summary export loaded the golden manifest without consulting that gate. A same-tenant reader whose share had been removed, or who never had one, could still receive the pinned report. Sibling downloads already re-checked the share first: consulting DOCX (`DocxExportController`) and the run export zip (`RevokedArchitectureShareExportSqlIntegrationTests`).

The share service reads the repository on each call. It does not cache the allow/deny decision. After the share row is deleted, the next request on this path is not found, including a request for a newer run.

## What was not this path

`GET /v1/roi/sponsor-report` and `GET /v1/reports/sponsor-report` are project aggregates. The ROI summary cache key is `sponsor-roi:summary:{tenant}:{workspace}:{project}` and has no actor or share in it. An authorized packet may still embed that project summary. Quarterly board-pack PDF is also project-period scope. Those surfaces were not changed. This closeout does not claim they hide restricted architectures.

Out-of-band copies already emailed or downloaded are not recalled. Recording a new send now hits the same live gate.

FND-061 and FND-177 stay closed. No new authorization architecture.

## Shipped

| Area | Evidence |
| --- | --- |
| Pilot run reads | `PilotsController.EnsureRunSealedManifestReadAllowedAsync` calls the share gate before `GetRunDetailAsync` |
| Sponsor summary export | `ArchitectureExportController.EnsureSealedManifestReadAllowedAsync` does the same |
| Regression | `SponsorReportShareAccessTests` — denial does not load the manifest or build the packet, PDF, or Markdown; an allowed share still returns the packet |

## Verification

```bash
export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.Api.Tests/ArchLucid.Api.Tests.csproj --filter 'FullyQualifiedName~SponsorReportShareAccessTests|FullyQualifiedName~ArchitectureExportControllerTests|FullyQualifiedName~Wave73SealedManifestRuntimeConflictTests|FullyQualifiedName~SealedManifestRuntimeConflictVerificationBatch2Tests|FullyQualifiedName~SealedManifestRuntimeConflictVerificationBatch3Tests'
```

Observed locally: **24 passed**, 0 failed, 0 skipped. That set includes the four new share-ordering tests and the existing sponsor-summary and pilot sealed-manifest controller tests.

## Investigation prompt

Historical agent workflow (updated to match this closeout): [`.cursor/prompts/fnd-207-sponsor-report-share-authorization-closeout.md`](../../.cursor/prompts/fnd-207-sponsor-report-share-authorization-closeout.md).

## Out of scope

- Filtering project-level sponsor ROI, the reports sponsor summary, or the quarterly board pack by architecture share.
- Recalling a file that already left the product.
- Hosted proof that a deployed cache TTL matches this build. The share decision itself is not cached in code.
