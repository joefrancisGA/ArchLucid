using ArchLucid.Api.Configuration;
using ArchLucid.Application;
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
            return NotFound();

        ScopeContext scope = scopeProvider.GetCurrentScope();
        if (!options.Value.Allows(scope))
            return NotFound();

        if (request?.Left is not { } left || request.Right is not { } right || !left.IsValid() || !right.IsValid())
            return BadRequest("Two valid sealed finding selections are required.");

        try
        {
            EvidenceBoundFindingDeduplication.Disposition? disposition =
                await reviewService.ReviewAsync(scope, left, right, request.Proposal, ct);
            return disposition is null ? NotFound() : Ok(new { disposition = disposition.Value.ToString() });
        }
        catch (ConflictException)
        {
            return Conflict("Selected evidence failed sealed-manifest verification.");
        }
    }
}
