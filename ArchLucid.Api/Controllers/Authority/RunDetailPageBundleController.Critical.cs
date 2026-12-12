using ArchLucid.Api.Contracts;
using ArchLucid.Api.Models.Runs;
using ArchLucid.Api.Support;
using ArchLucid.Application;
using ArchLucid.Application.Runs;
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
            RunDetailPageBundleAuthorizedRead authorized = await TryBeginPageBundleReadAsync(
                    runId,
                    (scope, id, ct) => _queryService.GetRunDetailForBuyerSummaryAsync(scope, id, ct),
                    cancellationToken)
                .ConfigureAwait(false);

            if (authorized.Terminal is not null)
                return authorized.Terminal;

            RunDetailDto sealedGuardDetail = authorized.RequireDetail();

            // Buyer-summary preamble already seals a hydrated golden manifest; only reload when pinned but unhydrated.

            if (sealedGuardDetail.Run.GoldenManifestId is Guid
                && sealedGuardDetail.GoldenManifest is null)
            {
                IActionResult? sealedGuardResult = await EnsureCriticalSealedManifestReadAllowedAsync(
                        authorized.Scope,
                        sealedGuardDetail,
                        runId,
                        cancellationToken)
                    .ConfigureAwait(false);

                if (sealedGuardResult is not null)
                    return sealedGuardResult;
            }
            RunDetailCriticalPageBundleReadModel bundle = await _criticalPageBundleReadService
                .TryBuildFromBuyerSummaryProjectionAsync(
                    authorized.Scope,
                    runId,
                    sealedGuardDetail,
                    cancellationToken)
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