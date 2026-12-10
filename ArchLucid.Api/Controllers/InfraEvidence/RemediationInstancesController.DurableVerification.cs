using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Scoping;

using Microsoft.AspNetCore.Mvc;

namespace ArchLucid.Api.Controllers.InfraEvidence;

public sealed partial class RemediationInstancesController
{
    /// <summary>FND-144 milestone evaluation from independently supplied receipts (advisory only).</summary>
    [MutatingAuditExcluded("Advisory durable-verification evaluation; no tenant state mutation.")]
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
                TimeProvider.System.GetUtcNow());

            return Ok(response);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
    }
}