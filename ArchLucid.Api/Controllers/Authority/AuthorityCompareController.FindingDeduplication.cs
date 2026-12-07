using ArchLucid.Api.Configuration;
using ArchLucid.Api.ProblemDetails;
using ArchLucid.Application;
using ArchLucid.Host.Core.ProblemDetails;
using ArchLucid.Application.Findings;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Scoping;
using ArchLucid.Decisioning.Findings;

using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace ArchLucid.Api.Controllers.Authority;

public sealed partial class AuthorityCompareController
{
    public sealed record FindingDeduplicationPreviewRequest(
        EvidenceBoundFindingPairReviewService.Selection? Left,
        EvidenceBoundFindingPairReviewService.Selection? Right,
        EvidenceBoundFindingDeduplication.Proposal? Proposal = null);

    // idempotency-posture: operator-documented-safe-retry
    [HttpPost("finding-deduplication-preview")]
    [ApiExplorerSettings(IgnoreApi = true)]
    [RequestSizeLimit(32 * 1024)]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [MutatingAuditExcluded("Finding deduplication preview classifies authorized sealed evidence without mutations.")]
    public async Task<IActionResult> PreviewFindingDeduplication(
        [FromBody] FindingDeduplicationPreviewRequest? request,
        [FromServices] IOptions<FindingDeduplicationPreviewOptions> options,
        [FromServices] EvidenceBoundFindingPairReviewService reviewService,
        CancellationToken ct)
    {
        if (!options.Value.Enabled)
        {
            return this.NotFoundProblem(
                "Finding deduplication preview is not available.",
                ProblemTypes.ResourceNotFound);
        }

        ScopeContext scope = scopeProvider.GetCurrentScope();
        if (!options.Value.Allows(scope))
        {
            return this.NotFoundProblem(
                "Finding deduplication preview is not available for this scope.",
                ProblemTypes.ResourceNotFound);
        }

        if (request?.Left is not { } left || request.Right is not { } right || !left.IsValid() || !right.IsValid())
        {
            return this.BadRequestProblem(
                "Two valid sealed finding selections are required.",
                ProblemTypes.ValidationFailed);
        }

        try
        {
            EvidenceBoundFindingDeduplication.Disposition? disposition =
                await reviewService.ReviewAsync(scope, left, right, request.Proposal, ct);
            return disposition is null
                ? this.NotFoundProblem(
                    "Finding deduplication preview could not classify the selected evidence.",
                    ProblemTypes.ResourceNotFound)
                : Ok(new { disposition = disposition.Value.ToString() });
        }
        catch (ConflictException ex)
        {
            return MapCompareSealedManifestConflict(ex);
        }
    }
}
