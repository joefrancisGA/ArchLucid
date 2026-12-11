# FND-207 — Shared sponsor-report revision authorization (investigation / closeout)

**Status on master (2026-12-10):** Engineering **closed** — see [`docs/assurance/FND207_ENGINEERING_CLOSEOUT.md`](../../docs/assurance/FND207_ENGINEERING_CLOSEOUT.md). Backlog row removed.

Use this prompt only to **re-verify** after material auth changes or to extend scope (e.g. project-level ROI aggregates).

## Goal (original)

For **one pinned per-run sponsor-report delivery path**, confirm that delivery consults **current** architecture-share authorization before loading the committed (pinned) manifest, and that revocation blocks the next download.

## Pinned path (as shipped)

**Per-run sponsor artifacts** (not `v1/roi/sponsor-report` aggregates):

| Route | Role |
| --- | --- |
| `GET /v1/pilots/runs/{runId}/sponsor-review-packet` | Pinned committed-run sponsor packet |
| Pilot sealed-manifest guard surfaces | Proof pack, first-value report, one-pager PDF, preliminary-share actions |
| `GET /v1/architecture/run/{runId}/export/summary` | Sponsor one-pager Markdown |

**Authorization:** `ReadAuthority` + `ArchitectureShareAccessGate.EnsureRunReadAllowedAsync` **before** `GetRunDetailAsync` / manifest load (`PilotsController.SealedManifestGuard`, `ArchitectureExportController.SealedManifestGuard`).

**Revision:** Committed run’s golden manifest (hash-checked); newer review = different `runId`.

## Explicitly out of scope (unchanged)

- `GET /v1/roi/sponsor-report*` and `GET /v1/reports/sponsor-report` (tenant/project rollups; no per-actor share filter on rollup cache key).
- Recalling files already emailed or downloaded offline.

## Verification

```bash
export PATH="$HOME/.dotnet:$PATH"
dotnet test ArchLucid.Api.Tests/ArchLucid.Api.Tests.csproj \
  --filter 'FullyQualifiedName~SponsorReportShareAccessTests|FullyQualifiedName~ArchitectureExportControllerTests|FullyQualifiedName~Wave73SealedManifestRuntimeConflictTests|FullyQualifiedName~SealedManifestRuntimeConflictVerificationBatch2Tests|FullyQualifiedName~SealedManifestRuntimeConflictVerificationBatch3Tests'
```

## Agent constraints

- Default model: `composer-2.5`.
- Do not reopen FND-061 / FND-177 unless a new bypass is proven.
