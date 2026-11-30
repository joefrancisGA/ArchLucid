using System.Text;

using ArchLucid.Api.ProblemDetails;
using ArchLucid.Application;
using ArchLucid.Application.InfraEvidence.Mermaid;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.Authorization;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.ProductLine;
using ArchLucid.Core.Scoping;

using Asp.Versioning;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace ArchLucid.Api.Controllers.OperationalSecurity;

[ApiController]
[ApiExplorerSettings(IgnoreApi = true)] // Same opt-in rollout as the free public IP preview.
[Authorize(Policy = ArchLucidPolicies.ReadAuthority)]
[ApiVersion("1.0")]
[Route("v{version:apiVersion}/securenow/free/architecture-diagram")]
[EnableRateLimiting("fixed")]
public sealed class SecureNowFreeArchitectureDiagramController(
    IInfraEvidenceSnapshotMermaidService renderer,
    IScopeContextProvider scopeProvider,
    IProductLineRequestAccessor productLine,
    IOptionsSnapshot<SecureNowFreePublicIpAssessmentOptions> options) : ControllerBase
{
    private const string NotFoundDetail = "The architecture diagram was not found.";

    [HttpGet("{snapshotId:guid}")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Download(Guid snapshotId, CancellationToken cancellationToken = default)
    {
        ScopeContext scope = scopeProvider.GetCurrentScope();
        SecureNowFreePublicIpAssessmentOptions rollout = options.Value;
        if (productLine.GetEffectiveProductLine() != EffectiveProductLineKind.Security
            || !rollout.EnableFullArchitectureDiagram || !rollout.Allows(scope))
            return this.NotFoundProblem(NotFoundDetail, ProblemTypes.ResourceNotFound);

        if (snapshotId == Guid.Empty || Request.Query.Count != 0)
            return this.BadRequestProblem("Only the full diagram for a specified snapshot is available.", ProblemTypes.ValidationFailed);

        try
        {
            InfraEvidenceMermaidServiceResult<InfraEvidenceMermaidRenderResponse> result =
                await renderer.TryGetMermaidAsync(scope, snapshotId, "full", null, null, cancellationToken: cancellationToken);

            if (result.IsNotFound)
                return this.NotFoundProblem(NotFoundDetail, ProblemTypes.ResourceNotFound);

            if (!result.Succeeded || result.Value is not { } diagram || diagram.SnapshotId != snapshotId
                || !string.Equals(diagram.Mode, "full", StringComparison.OrdinalIgnoreCase)
                || string.IsNullOrWhiteSpace(diagram.Mermaid))
            {
                return this.ConflictProblem("A full diagram could not be produced from the stored snapshot.", ProblemTypes.Conflict);
            }

            // Return only the diagram, not paid outline, analysis, fallback or metadata payloads.
            byte[] data = Encoding.UTF8.GetBytes(
                "%% Stored inventory only; missing nodes or links do not establish absence of risk. No live traffic was assessed.\n"
                + diagram.Mermaid);
            return File(data, "text/x-mermaid; charset=utf-8", $"architecture-{snapshotId:D}.mmd");
        }
        catch (ConflictException)
        {
            return this.ConflictProblem("The snapshot evidence could not be verified.", ProblemTypes.Conflict);
        }
    }
}
