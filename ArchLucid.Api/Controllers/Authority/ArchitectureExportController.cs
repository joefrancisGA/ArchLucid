using ArchLucid.Api.Attributes;
using ArchLucid.Api.ProblemDetails;
using IArchitectureShareAccessGate = ArchLucid.Api.Support.IArchitectureShareAccessGate;
using ArchLucid.Application;
using ArchLucid.Application.Exports;
using ArchLucid.Application.Runs;
using ArchLucid.Core.Authorization;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Tenancy;
using ArchLucid.Decisioning.Interfaces;
using ArchLucid.Persistence.Queries;

using Asp.Versioning;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace ArchLucid.Api.Controllers.Authority;

/// <summary>Markdown sponsor summaries and related run export variants.</summary>
[ApiController]
[Authorize(Policy = ArchLucidPolicies.ReadAuthority)]
[ApiVersion("1.0")]
[Route("v{version:apiVersion}/architecture")]
[EnableRateLimiting("fixed")]
[RequiresCommercialTenantTier(TenantTier.Standard)]
public sealed partial class ArchitectureExportController(
    IRunSummaryOnePagerExportService exportService,
    IOptionsMonitor<GenerateRunSummaryOptions> generateRunSummaryOptions,
    IScopeContextProvider scopeContextProvider,
    IAuthorityQueryService authorityQueryService,
    IManifestHashService manifestHashService,
    IArchitectureShareAccessGate architectureShareAccessGate) : ControllerBase
{
    private readonly IArchitectureShareAccessGate _architectureShareAccessGate =
        architectureShareAccessGate ?? throw new ArgumentNullException(nameof(architectureShareAccessGate));

    private readonly IOptionsMonitor<GenerateRunSummaryOptions> _generateRunSummaryOptions =
        generateRunSummaryOptions ?? throw new ArgumentNullException(nameof(generateRunSummaryOptions));

    private readonly IScopeContextProvider _scopeContextProvider =
        scopeContextProvider ?? throw new ArgumentNullException(nameof(scopeContextProvider));

    private readonly IAuthorityQueryService _authorityQueryService =
        authorityQueryService ?? throw new ArgumentNullException(nameof(authorityQueryService));

    private readonly IManifestHashService _manifestHashService =
        manifestHashService ?? throw new ArgumentNullException(nameof(manifestHashService));

    /// <summary>Downloads an AI-assisted sponsor one-pager for a committed run.</summary>
    [HttpGet("run/{runId}/export/summary")]
    [Produces("text/markdown")]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ExportRunSummary(
        [FromRoute] string runId,
        CancellationToken cancellationToken)
    {
        try
        {
            if (!AuthorityRunIdentifier.TryParse(runId, out _))
                return this.NotFoundProblem($"Run '{runId}' was not found.", ProblemTypes.RunNotFound);

            if (!_generateRunSummaryOptions.CurrentValue.Enabled)
            {
                return this.NotFoundProblem(
                    "Run summary export is not enabled for this deployment.",
                    ProblemTypes.ResourceNotFound);
            }

            IActionResult? sealedGuardResult = await EnsureSealedManifestReadAllowedAsync(runId.Trim(), cancellationToken);

            if (sealedGuardResult is not null)
                return sealedGuardResult;

            RunSummaryOnePagerExportResult result = await exportService.GenerateMarkdownAsync(runId.Trim(), cancellationToken);
            return File(result.Content, result.ContentType, result.FileName);
        }
        catch (RunNotFoundException)
        {
            return this.NotFoundProblem($"Run '{runId}' was not found.", ProblemTypes.RunNotFound);
        }
        catch (ConflictException conflict)
        {
            return MapArchitectureExportSealedManifestConflict(conflict);
        }
        catch (CareerArtifactExportBlockedException ex)
        {
            return this.CareerArtifactBlockedProblem(ex.Message, ex.BlockReasonCode);
        }
    }
}
