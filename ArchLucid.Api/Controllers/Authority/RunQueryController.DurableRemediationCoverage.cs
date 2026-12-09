using ArchLucid.Application.InfraEvidence.RemediationInstances;
using ArchLucid.Core.Audit;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.Scoping;

using Microsoft.AspNetCore.Mvc;

namespace ArchLucid.Api.Controllers.Authority;

public sealed partial class RunQueryController
{
    /// <summary>FND-144 read-only milestone evaluation from supplied evidence receipts (no mutation).</summary>
    [HttpPost("reviews/{runId}/durable-remediation-coverage/evaluate")]
    [ProducesResponseType(typeof(DurableRemediationCoverageResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [MutatingAuditExcluded("Read-only durable remediation milestone evaluation from client-supplied evidence receipts.")]
    public async Task<IActionResult> EvaluateDurableRemediationCoverage(
        [FromRoute] string runId,
        [FromBody] DurableRemediationCoverageEvaluateRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        IActionResult? sealedGuardResult = await EnsureRunReadBoundaryAsync(runId, cancellationToken).ConfigureAwait(false);

        if (sealedGuardResult is not null)
        {
            return sealedGuardResult;
        }

        ScopeContext scope = scopeProvider.GetCurrentScope();
        ProjectScopeKey projectScope = ProjectScopeKey.Create(scope.TenantId, scope.WorkspaceId, scope.ProjectId);
        DateTimeOffset evaluatedUtc = TimeProvider.System.GetUtcNow();

        try
        {
            DurableRemediationCoverageResponse response = durableRemediationCoverageApplicationService.Evaluate(
                projectScope,
                request,
                evaluatedUtc);

            return Ok(response);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new Microsoft.AspNetCore.Mvc.ProblemDetails
            {
                Title = "Invalid milestone evidence.",
                Detail = ex.Message,
            });
        }
    }
}