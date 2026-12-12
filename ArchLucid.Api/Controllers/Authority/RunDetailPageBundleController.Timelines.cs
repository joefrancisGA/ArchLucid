using ArchLucid.Api.Contracts;
using ArchLucid.Api.Models.Runs;
using ArchLucid.Api.ProblemDetails;
using ArchLucid.Api.Support;
using ArchLucid.Application;
using ArchLucid.Application.Runs;
using ArchLucid.Persistence.Queries;

using Microsoft.AspNetCore.Mvc;

namespace ArchLucid.Api.Controllers.Authority;

public sealed partial class RunDetailPageBundleController
{
    /// <summary>Below-fold timelines bundle: pipeline audit trail + stage outcomes.</summary>
    [HttpGet("timelines-bundle")]
    [ProducesResponseType(typeof(RunDetailTimelinesBundleResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> GetTimelinesBundle(Guid runId, CancellationToken cancellationToken)
    {
        try
        {
            RunDetailPageBundleAuthorizedRead authorized = await TryBeginPageBundleReadAsync(
                    runId,
                    (scope, id, ct) => _queryService.GetRunDetailAsync(scope, id, ct),
                    cancellationToken)
                .ConfigureAwait(false);

            if (authorized.Terminal is not null)
                return authorized.Terminal;

            RunDetailDto? detail = await _queryService
                .GetRunDetailForManifestCompareAsync(authorized.Scope, runId, cancellationToken)
                .ConfigureAwait(false);

            if (detail is null)
            {
                return this.NotFoundProblem($"Run '{runId}' was not found.", ProblemTypes.RunNotFound);
            }

            IActionResult? sealedGuardResult = EnsureSealedManifestReadAllowed(detail, runId);

            if (sealedGuardResult is not null)
                return sealedGuardResult;

            RunDetailTimelinesBundleReadModel? bundle = await _timelinesBundleReadService
                .TryBuildAsync(authorized.Scope, runId, cancellationToken)
                .ConfigureAwait(false);

            if (bundle is null)
            {
                return this.NotFoundProblem($"Run '{runId}' was not found.", ProblemTypes.RunNotFound);
            }

            IReadOnlyList<RunPipelineTimelineItemResponse> pipeline = bundle.PipelineTimeline
                .Select(static i => new RunPipelineTimelineItemResponse
                {
                    EventId = i.EventId,
                    OccurredUtc = i.OccurredUtc,
                    EventType = i.EventType,
                    ActorUserName = i.ActorUserName,
                    CorrelationId = i.CorrelationId,
                })
                .ToList();

            RunDetailTimelinesBundleResponse body = new()
            {
                PipelineTimeline = pipeline,
                StageTimeline = bundle.StageTimeline,
            };

            return Ok(body);
        }
        catch (ConflictException ex)
        {
            return MapRunDetailPageBundleSealedManifestConflict(ex);
        }
    }
}