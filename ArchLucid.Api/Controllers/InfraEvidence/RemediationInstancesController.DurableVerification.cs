using ArchLucid.Contracts.InfraEvidence;

using Microsoft.AspNetCore.Mvc;

namespace ArchLucid.Api.Controllers.InfraEvidence;

public sealed partial class RemediationInstancesController
{
    /// <summary>FND-144 milestone evaluation from independently supplied receipts (advisory only).</summary>
    [HttpPost("durable-verification/evaluate")]
    [ProducesResponseType(typeof(DurableRemediationVerificationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public IActionResult EvaluateDurableVerification([FromBody] DurableRemediationVerificationRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        ScopeContext scope = scopeProvider.GetCurrentScope();
        ProjectScopeKey projectScope = ProjectScopeKey.Create(scope.TenantId, scope.WorkspaceId, scope.ProjectId);

        try
        {
            DurableRemediationVerificationResponse response = durableRemediationVerificationService.Evaluate(
                projectScope,
                request,
                DateTimeOffset.UtcNow);

            return Ok(response);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
    }
}