using ArchLucid.Core.Audit;
using ArchLucid.Api.ProblemDetails;
using ArchLucid.Application.Common;
using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Core.Authorization;
using ArchLucid.Core.Scoping;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArchLucid.Api.Controllers.OperationalSecurity;

[ApiController]
[Authorize(Policy = ArchLucidPolicies.ExecuteAuthority)]
[ApiVersion("1.0")]
[Route("v{version:apiVersion}/operational-security/malicious-dependency")]
public sealed class MaliciousDependencyAuthorizedEvidenceController(
    IMaliciousDependencyAuthorizedEvidenceService service,
    IScopeContextProvider scopeProvider,
    IActorContext actorContext) : ControllerBase
{
    [HttpPost("assess-ingest")]
    [MutatingAuditExcluded("Audit: OperationalSecurityFindingIngestService logs Ingested/Deduplicated via IAuditService.")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType(typeof(MaliciousDependencyAuthorizedEvidenceResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> AssessIngestAsync(
        [FromBody] MaliciousDependencyAuthorizedEvidenceRequest? request,
        CancellationToken cancellationToken = default)
    {
        if (request is null || request.Artifacts.Count == 0)
            return this.BadRequestProblem("At least one authorized evidence artifact is required.");

        ScopeContext scope = scopeProvider.GetCurrentScope();
        if (request.Scope.TenantId != scope.TenantId || request.Scope.WorkspaceId != scope.WorkspaceId ||
            request.Scope.ProjectId != scope.ProjectId)
            return this.BadRequestProblem("Request scope must match the authenticated workspace scope.");

        MaliciousDependencyAuthorizedEvidenceResult result = await service.AssessIngestAsync(
            scope,
            request,
            actorContext.GetActorId(),
            cancellationToken);
        return Ok(result);
    }
}