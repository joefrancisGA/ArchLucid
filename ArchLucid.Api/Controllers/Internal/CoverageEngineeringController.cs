using ArchLucid.Api.Attributes;
using ArchLucid.Application.Common;
using ArchLucid.Core.Analysis;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Authorization;
using ArchLucid.Core.Persistence.ApplicationPorts.AnalysisRecovery;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Tenancy;

using Asp.Versioning;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ArchLucid.Api.Controllers.Internal;

/// <summary>Project engineering review of analytical coverage, not customer remediation or security approval.</summary>
[ApiController]
[Authorize(Policy = ArchLucidPolicies.AdminAuthority)]
[ApiVersion("1.0")]
[Route("v{version:apiVersion}/internal/engineering/coverage-gaps")]
[EnableRateLimiting("fixed")]
[RequiresCommercialTenantTier(TenantTier.Standard)]
public sealed class CoverageEngineeringController(
    ICoverageEngineeringRepository repository, IScopeContextProvider scopes, IActorContext actors, TimeProvider clock) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<CoverageEngineeringCase>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListCases(CancellationToken ct) =>
        Ok(await repository.ListCasesAsync(ProjectScopeKey.From(scopes.GetCurrentScope()), ct));

    [HttpGet("metrics")]
    [ProducesResponseType(typeof(CoverageEngineeringMetrics), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMetrics(CancellationToken ct) =>
        Ok(await repository.GetMetricsAsync(ProjectScopeKey.From(scopes.GetCurrentScope()), ct));

    [HttpGet("{caseId:guid}/impacts")]
    [ProducesResponseType(typeof(IReadOnlyList<CoverageEngineeringImpact>), StatusCodes.Status200OK)]
    public async Task<IActionResult> ListImpacts(Guid caseId, CancellationToken ct) =>
        Ok(await repository.ListImpactsAsync(ProjectScopeKey.From(scopes.GetCurrentScope()), caseId, ct));

    // idempotency-posture: operator-documented-safe-retry
    // A successful submission appends a review. After a timeout or uncertain response,
    // read the scoped case before resubmitting. Do not retry automatically or in parallel.
    [HttpPost("{caseId:guid}/review")]
    [MutatingAuditExcluded("The scoped engineering repository appends the authenticated review and its rationale in the same transaction.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RecordReview(Guid caseId, [FromBody] CoverageEngineeringReview review, CancellationToken ct)
    {
        const string delegatedScopeClaim = "http://schemas.microsoft.com/identity/claims/scope";
        string actorId = actors.GetActorId();

        if (!actorId.StartsWith("jwt:", StringComparison.Ordinal) ||
            !User.Claims.Any(claim => (claim.Type is "scp" or delegatedScopeClaim) && !string.IsNullOrWhiteSpace(claim.Value)))
            return Forbid();

        // Assignment is a claim by the authenticated project administrator, never an untrusted identity from the request.
        var request = review with { OwnerId = review.Code == "assign" ? actorId : null };
        bool recorded = await repository.ReviewAsync(ProjectScopeKey.From(scopes.GetCurrentScope()), caseId, actorId,
            request, clock.GetUtcNow().UtcDateTime, ct);
        return recorded ? NoContent() : Conflict();
    }
}
