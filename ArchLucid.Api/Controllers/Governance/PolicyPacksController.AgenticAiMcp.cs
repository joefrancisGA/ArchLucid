using ArchLucid.Api.ProblemDetails;
using ArchLucid.Application.Governance.AgenticAiMcp;
using ArchLucid.Contracts.Governance.PolicyPacks;

using Microsoft.AspNetCore.Mvc;

namespace ArchLucid.Api.Controllers.Governance;

public sealed partial class PolicyPacksController
{
    /// <summary>AI-06 bundled rule proof disposition (SecureNow path vs GPI) for operator pack detail.</summary>
    [HttpGet("agentic-ai-06/proof-disposition")]
    [ProducesResponseType(typeof(AgenticAiMcpProofDispositionCatalogResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAgenticAiMcpProofDispositionCatalog(
        [FromQuery] Guid? runId,
        CancellationToken cancellationToken = default)
    {
        AgenticAiMcpProofDispositionCatalogResponse? catalog = AgenticAiMcpProofDispositionCatalogBuilder.TryBuild();

        if (catalog is null)
            return this.NotFoundProblem(
                "Agentic AI MCP proof disposition catalog is not available.",
                ProblemTypes.ResourceNotFound);

        if (runId is not Guid runKey || runKey == Guid.Empty)
            return Ok(catalog);

        IReadOnlyList<AgenticAiMcpRunRuleProofStatusRow>? runStatuses =
            await _agenticAiMcpRunRuleProofQuery
                .TryGetAssignedRuleStatusesAsync(runKey, cancellationToken)
                .ConfigureAwait(false);

        if (runStatuses is null)
            return this.NotFoundProblem(
                "Assigned rule proof statuses were not found for this run.",
                ProblemTypes.ResourceNotFound);

        AgenticAiMcpProofDispositionCatalogResponse enriched = new()
        {
            PackDisplayName = catalog.PackDisplayName,
            FrameworkMappingDisclaimer = catalog.FrameworkMappingDisclaimer,
            Rules = catalog.Rules,
            RunId = runKey.ToString("D"),
            RunProofStatuses = runStatuses,
        };

        return Ok(enriched);
    }
}