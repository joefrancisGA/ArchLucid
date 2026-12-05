using ArchLucid.Api.Attributes;
using ArchLucid.Api.ProblemDetails;
using ArchLucid.Api.Support;
using ArchLucid.Application;
using ArchLucid.Application.InfraEvidence.EvidenceContradictions;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.Authorization;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Tenancy;
using ArchLucid.Decisioning.Interfaces;
using ArchLucid.Persistence.Queries;

using Asp.Versioning;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ArchLucid.Api.Controllers.Findings;

/// <summary>Authorized engineering case link for a retained evidence-contradiction pin (FND-115).</summary>
[ApiController]
[Authorize(Policy = ArchLucidPolicies.ReadAuthority)]
[ApiVersion("1.0")]
[Route("v{version:apiVersion}/runs")]
[EnableRateLimiting("fixed")]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
[RequiresCommercialTenantTier(TenantTier.Standard)]
public sealed partial class EvidenceContradictionCaseLinkController(
    IAuthorityQueryService authorityQuery,
    IEvidenceContradictionEngineeringCaseLinkQuery caseLinkQuery,
    IScopeContextProvider scopeProvider,
    IManifestHashService manifestHashService,
    IArchitectureShareAccessGate architectureShareAccessGate,
    IAuthorizationService authorization) : ControllerBase
{
    [HttpGet("{runId:guid}/findings/{findingId}/evidence-contradiction/engineering-case-link")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType(typeof(EvidenceContradictionEngineeringCaseLinkResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> GetEngineeringCaseLinkAsync(
        Guid runId,
        string findingId,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(findingId))
            return this.BadRequestProblem("Finding id is required.", ProblemTypes.ValidationFailed);

        string trimmedFindingId = findingId.Trim();

        if (trimmedFindingId.Length > 128)
            return this.BadRequestProblem("Finding id exceeds maximum length (128).", ProblemTypes.ValidationFailed);

        ScopeContext scope = scopeProvider.GetCurrentScope();

        IActionResult? accessResult =
            await architectureShareAccessGate.EnsureRunReadAllowedAsync(this, User, scope, runId, cancellationToken);

        if (accessResult is not null)
            return accessResult;

        IActionResult? sealedGuardResult =
            await EnsureSealedManifestReadAllowedAsync(scope, runId, cancellationToken);

        if (sealedGuardResult is not null)
            return sealedGuardResult;

        RunDetailDto? detail = await authorityQuery.GetRunDetailAsync(scope, runId, cancellationToken);

        if (detail is null)
            return this.NotFoundProblem("Run not found.", ProblemTypes.RunNotFound);

        bool reviewerMayReadEngineeringCases = (await authorization
            .AuthorizeAsync(User, null, ArchLucidPolicies.AdminAuthority)
            .ConfigureAwait(false)).Succeeded;

        EvidenceContradictionEngineeringCaseLinkResponse? link = await caseLinkQuery
            .TryGetAsync(scope, reviewerMayReadEngineeringCases, detail, trimmedFindingId, cancellationToken)
            .ConfigureAwait(false);

        if (link is null)
            return this.NotFoundProblem(
                "No retained evidence-contradiction pin matched this finding.",
                ProblemTypes.ResourceNotFound);

        return Ok(link);
    }
}