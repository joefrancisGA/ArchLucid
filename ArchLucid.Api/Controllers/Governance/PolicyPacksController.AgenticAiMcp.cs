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
    public IActionResult GetAgenticAiMcpProofDispositionCatalog()
    {
        AgenticAiMcpProofDispositionCatalogResponse? catalog = AgenticAiMcpProofDispositionCatalogBuilder.TryBuild();

        if (catalog is null)
            return NotFound();

        return Ok(catalog);
    }
}