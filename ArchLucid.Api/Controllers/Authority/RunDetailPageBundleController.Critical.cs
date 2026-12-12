using ArchLucid.Api.Contracts;
using ArchLucid.Api.Models.Runs;
using ArchLucid.Api.ProblemDetails;
using ArchLucid.Api.Support;
using ArchLucid.Application;
using ArchLucid.Application.Runs;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Queries;

using Microsoft.AspNetCore.Mvc;

namespace ArchLucid.Api.Controllers.Authority;

public sealed partial class RunDetailPageBundleController
{
    /// <summary>First-paint bundle: buyer summary + progress + manifest summary + artifacts.</summary>
    [HttpGet("critical-page-bundle")]
    [ProducesResponseType(typeof(RunDetailCriticalPageBundleResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> GetCriticalPageBundle(Guid runId, CancellationToken cancellationToken)
    {
        try
        {
            ScopeContext scope = _scopeProvider.GetCurrentScope();

            IActionResult? denied = await EnsurePageBundleRunShareReadAllowedAsync(
                scope, runId, cancellationToken);

            if (denied is not null)
                return denied;

            RunDetailDto? sealedGuardDetail =
                await _queryService.GetRunDetailForBuyerSummaryAsync(scope, runId, cancellationToken)
                    .ConfigureAwait(false);

            if (sealedGuardDetail is null)
            {
                return this.NotFoundProblem($"Run '{runId}' was not found.", ProblemTypes.RunNotFound);
            }

            IActionResult? sealedGuardResult = await EnsureCriticalSealedManifestReadAllowedAsync(
                    scope,
                    sealedGuardDetail,
                    runId,
                    cancellationToken)
                .ConfigureAwait(false);

            if (sealedGuardResult is not null)
                return sealedGuardResult;

            RunDetailCriticalPageBundleReadModel bundle = await _criticalPageBundleReadService
                .TryBuildFromBuyerSummaryProjectionAsync(scope, runId, sealedGuardDetail, cancellationToken)
                .ConfigureAwait(false);

            RunDetailCriticalPageBundleResponse body = new()
            {
                BuyerSummary = bundle.BuyerSummary,
                ProgressSummary = bundle.ProgressSummary is null
                    ? null
                    : ToRunSummaryResponse(bundle.ProgressSummary),
                ManifestSummary = bundle.ManifestSummary is null
                    ? null
                    : ToManifestSummaryResponse(bundle.ManifestSummary),
                Artifacts = bundle.ManifestId.HasValue
                    ? RunArtifactDescriptorResponses.MergeForRun(
                        bundle.ManifestId.Value,
                        runId,
                        bundle.ManifestArtifacts,
                        bundle.VerificationArtifacts)
                    : [],
            };

            return Ok(body);
        }
        catch (ConflictException ex)
        {
            return MapRunDetailPageBundleSealedManifestConflict(ex);
        }
    }
}