using ArchLucid.Api.Attributes;
using ArchLucid.Api.Security;
using ArchLucid.Application.Common;
using ArchLucid.Application.InfraEvidence.RemediationMetrics;
using ArchLucid.Core.Authorization;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Tenancy;

using Asp.Versioning;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ArchLucid.Api.Controllers.InfraEvidence;

[ApiController]
[Authorize(Policy = ArchLucidPolicies.ReadAuthority)]
[ApiVersion("1.0")]
[Route("v{version:apiVersion}/infra-evidence/remediation-factory")]
[EnableRateLimiting("fixed")]
[RequiresCommercialTenantTier(TenantTier.Standard)]
public sealed class RemediationFactoryWorkbenchController(
    IRemediationFactoryWorkbenchQueryService workbenchQueryService,
    IScopeContextProvider scopeProvider, SignedReviewedPortfolioReport? reviewedPortfolio = null) : ControllerBase
{
    [HttpGet("summary")]
    [ProducesResponseType(typeof(RemediationFactoryWorkbenchSummary), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSummary(CancellationToken cancellationToken = default)
    {
        ScopeContext scope = scopeProvider.GetCurrentScope();

        // The normal JSON summary is unchanged. Only the explicit operator view asks for solver work.
        if (string.Equals(ControllerContext.HttpContext?.Request.Query["view"].ToString(), "reviewed-portfolio", StringComparison.Ordinal))
        {
            Response.Headers.CacheControl = "private, no-store";
            if (scope.TenantId == Guid.Empty || scope.WorkspaceId == Guid.Empty || scope.ProjectId == Guid.Empty)
                return new JsonResult(new { reportHtml = (string?)null });

            string? html = reviewedPortfolio is null ? null
                : await reviewedPortfolio.ReadAsync(ProjectScopeKey.From(scope), cancellationToken);
            return new JsonResult(new { reportHtml = html });
        }

        RemediationFactoryWorkbenchSummary summary =
            await workbenchQueryService.GetSummaryAsync(scope, cancellationToken);

        return Ok(summary);
    }
}
