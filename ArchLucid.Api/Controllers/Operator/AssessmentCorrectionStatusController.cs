using ArchLucid.Api.Attributes;
using ArchLucid.Api.ProblemDetails;
using ArchLucid.Application.Analysis.HistoricalRevalidation;
using ArchLucid.Host.Core.ProblemDetails;
using ArchLucid.Core.Authorization;
using ArchLucid.Core.Tenancy;

using Asp.Versioning;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ArchLucid.Api.Controllers.Operator;

/// <summary>Read-side original versus corrected assessment status (FND-110). Does not append supersession rows.</summary>
[ApiController]
[Authorize(Policy = ArchLucidPolicies.AuthenticatedUserOnly)]
[ApiVersion("1.0")]
[Route("v{version:apiVersion}/operator/assessment-corrections")]
[EnableRateLimiting("fixed")]
[RequiresCommercialTenantTier(TenantTier.Standard)]
public sealed class AssessmentCorrectionStatusController(AssessmentCorrectionStatusService statusService) : ControllerBase
{
    private readonly AssessmentCorrectionStatusService _statusService =
        statusService ?? throw new ArgumentNullException(nameof(statusService));

    [HttpGet("{originalAssessmentId:guid}")]
    [Authorize(Policy = ArchLucidPolicies.ReadAuthority)]
    [ProducesResponseType(typeof(AssessmentCorrectionStatusProjection.View), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetStatusAsync(
        Guid originalAssessmentId,
        [FromQuery] string originalDescriptorSha256,
        [FromQuery] bool coverageComplete = true,
        CancellationToken cancellationToken = default)
    {
        if (originalAssessmentId == Guid.Empty)
        {
            return this.BadRequestProblem(
                "Original assessment id is required.",
                ProblemTypes.ValidationFailed);
        }

        AssessmentCorrectionStatusProjection.View view = await _statusService
            .GetStatusAsync(originalAssessmentId, originalDescriptorSha256, coverageComplete, cancellationToken)
            .ConfigureAwait(false);

        return Ok(view);
    }
}