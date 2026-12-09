using ArchLucid.Application.Architecture;
using ArchLucid.Contracts.Architecture;

using Microsoft.AspNetCore.Mvc;

namespace ArchLucid.Api.Controllers.Authority;

public sealed partial class RunQueryController
{
    /// <summary>FND-143 slice 3: prerequisite-aware Pareto compare over reviewed portfolio graph bindings.</summary>
    [HttpPost("reviews/{runId}/systemic-root-cause-remediation-advisory/portfolio-compare")]
    [ProducesResponseType(typeof(SystemicRootCausePortfolioCompareResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CompareSystemicRootCausePortfolioOptions(
        [FromRoute] string runId,
        [FromBody] SystemicRootCausePortfolioCompareRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        try
        {
            IActionResult? sealedGuardResult = await EnsureRunReadBoundaryAsync(runId, cancellationToken);

            if (sealedGuardResult is not null)
            {
                return sealedGuardResult;
            }

            SystemicRootCausePortfolioCompareResponse? response =
                await systemicRootCauseRemediationPortfolioCompareService
                    .TryCompareAsync(runId, request, cancellationToken)
                    .ConfigureAwait(false);

            return response is null ? NotFound() : Ok(response);
        }
        catch (ConflictException ex)
        {
            return MapProductRunQuerySealedManifestConflict(ex);
        }
    }

    /// <summary>FND-145 product receipt projection from FND-141–143 read models (checkpoints incomplete).</summary>
    [HttpGet("reviews/{runId}/systemic-remediation-assurance-receipt")]
    [ProducesResponseType(typeof(SystemicRemediationAssuranceReceiptResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> GetSystemicRemediationAssuranceReceipt(
        [FromRoute] string runId,
        CancellationToken cancellationToken)
    {
        try
        {
            IActionResult? sealedGuardResult = await EnsureRunReadBoundaryAsync(runId, cancellationToken);

            if (sealedGuardResult is not null)
            {
                return sealedGuardResult;
            }

            SystemicRootCauseCandidateResponse? candidates =
                await systemicRootCauseCandidateQueryService.TryGetByRunIdAsync(runId, cancellationToken)
                    .ConfigureAwait(false);

            if (candidates is null || candidates.Candidates.Count == 0)
            {
                return NotFound();
            }

            SystemicRootCauseRemediationAdvisoryResponse? advisory =
                await systemicRootCauseRemediationAdvisoryService.TryGetByRunIdAsync(runId, cancellationToken)
                    .ConfigureAwait(false);

            if (advisory is null)
            {
                return NotFound();
            }

            SystemicRemediationAssuranceReceiptResponse receipt =
                SystemicRemediationAssuranceReceiptBuilder.Build(runId, candidates, advisory);

            return Ok(receipt);
        }
        catch (ConflictException ex)
        {
            return MapProductRunQuerySealedManifestConflict(ex);
        }
    }
}