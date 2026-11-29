using ArchLucid.Api.ProblemDetails;
using ArchLucid.Application;
using ArchLucid.Application.Common;
using ArchLucid.Application.Findings;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Authorization;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArchLucid.Api.Controllers.Governance;

public sealed partial class GovernanceStickinessController
{
    public sealed record AcceptPreSealFindingConflictRequest(string? EvidenceRevision, string? Rationale);

    [ApiExplorerSettings(IgnoreApi = true)] // Opt-in operator preview until the durable review workflow is verified on SQL.
    [HttpGet("runs/{runId:guid}/pre-seal-finding-conflicts")]
    [Authorize(Policy = ArchLucidPolicies.ExecuteAuthority)]
    [ProducesResponseType(typeof(IReadOnlyList<PreSealFindingConflictReviewService.Review>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ListPreSealFindingConflicts(
        [FromRoute] Guid runId,
        [FromServices] PreSealFindingConflictReviewService review,
        CancellationToken cancellationToken)
    {
        IActionResult? denied = await RequireTenantAndWorkspaceOrNotFoundAsync(cancellationToken);
        if (denied is not null)
            return denied;

        var result = await review.ListAsync(_scopeContextProvider.GetCurrentScope(), runId, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    // idempotency-posture: operator-documented-safe-retry
    [ApiExplorerSettings(IgnoreApi = true)] // Opt-in operator preview, not part of the published customer contract.
    [HttpPost("runs/{runId:guid}/pre-seal-finding-conflicts/{conflictId}/accept-primary")]
    [Authorize(Policy = ArchLucidPolicies.ExecuteAuthority)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [MutatingAuditExcluded("Audit: PreSealFindingConflictReviewService durably records PreSealFindingConflictAccepted.")]
    public async Task<IActionResult> AcceptPreSealFindingConflictPrimary(
        [FromRoute] Guid runId,
        [FromRoute] string conflictId,
        [FromBody] AcceptPreSealFindingConflictRequest? request,
        [FromServices] PreSealFindingConflictReviewService review,
        [FromServices] IActorContext actors,
        CancellationToken cancellationToken)
    {
        if (runId == Guid.Empty || !Guid.TryParseExact(conflictId, "N", out _) ||
            request?.EvidenceRevision is not { Length: 64 } revision || !revision.All(Uri.IsHexDigit) ||
            request.Rationale is not { Length: <= 1000 } rationale || string.IsNullOrWhiteSpace(rationale))
            return this.BadRequestProblem("A conflict ID, evidence revision and rationale are required.", ProblemTypes.BadRequest);

        const string delegatedScopeClaim = "http://schemas.microsoft.com/identity/claims/scope";
        string actorId = actors.GetActorId();
        if (!actorId.StartsWith("jwt:", StringComparison.Ordinal) ||
            !User.Claims.Any(claim => (claim.Type is "scp" or delegatedScopeClaim) && !string.IsNullOrWhiteSpace(claim.Value)))
            return Forbid();

        IActionResult? denied = await RequireTenantAndWorkspaceOrNotFoundAsync(cancellationToken);
        if (denied is not null)
            return denied;

        try
        {
            bool accepted = await review.AcceptPrimaryAsync(_scopeContextProvider.GetCurrentScope(), runId,
                conflictId, revision, rationale, actorId, cancellationToken);
            return accepted ? NoContent() : NotFound();
        }
        catch (ConflictException ex)
        {
            return this.ConflictProblem(ex.Message, ProblemTypes.Conflict);
        }
    }
}
