using ArchLucid.Application;
using ArchLucid.Application.Architecture;
using ArchLucid.Contracts.Architecture;

using Microsoft.AspNetCore.Mvc;

namespace ArchLucid.Api.Controllers.Authority;

public sealed partial class RunQueryController
{
    /// <summary>FND-143 advisory causal-layer remediation options with deduplicated systemic benefit.</summary>
    [HttpGet("reviews/{runId}/systemic-root-cause-remediation-advisory")]
    [ProducesResponseType(typeof(SystemicRootCauseRemediationAdvisoryResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> GetSystemicRootCauseRemediationAdvisory(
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

            SystemicRootCauseRemediationAdvisoryResponse? response =
                await systemicRootCauseRemediationAdvisoryService
                    .TryGetByRunIdAsync(runId, cancellationToken)
                    .ConfigureAwait(false);

            return response is null ? NotFound() : Ok(response);
        }
        catch (ConflictException ex)
        {
            return MapProductRunQuerySealedManifestConflict(ex);
        }
    }
}