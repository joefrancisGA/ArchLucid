using ArchLucid.Application;
using ArchLucid.Application.Architecture;
using ArchLucid.Contracts.Architecture;

using Microsoft.AspNetCore.Mvc;

namespace ArchLucid.Api.Controllers.Authority;

public sealed partial class RunQueryController
{
    /// <summary>FND-141 deployment and configuration provenance graphs for the run's context snapshot.</summary>
    [HttpGet("reviews/{runId}/deployment-provenance")]
    [ProducesResponseType(typeof(DeploymentConfigurationProvenanceResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> GetDeploymentProvenance(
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

            DeploymentConfigurationProvenanceResponse? response =
                await deploymentConfigurationProvenanceQueryService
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