using ArchLucid.Application;
using ArchLucid.Application.Architecture;
using ArchLucid.Contracts.Architecture;

using Microsoft.AspNetCore.Mvc;

namespace ArchLucid.Api.Controllers.Authority;

public sealed partial class RunQueryController
{
    /// <summary>FND-142 deterministic shared-cause candidates derived from deployment provenance.</summary>
    [HttpGet("reviews/{runId}/systemic-root-cause-candidates")]
    [ProducesResponseType(typeof(SystemicRootCauseCandidateResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> GetSystemicRootCauseCandidates(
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

            SystemicRootCauseCandidateResponse? response =
                await systemicRootCauseCandidateQueryService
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