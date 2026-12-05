using ArchLucid.Api.ProblemDetails;
using ArchLucid.Application.InfraEvidence;

using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace ArchLucid.Api.Controllers.InfraEvidence;

public sealed partial class InfraEvidenceInventoryController
{
    [ApiExplorerSettings(IgnoreApi = true)] // First-party operator preview pending mounted posture verification.
    [HttpGet("posture-preview")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    [ProducesResponseType(typeof(SecureNowPostureOverview.View), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ReadPosturePreview([FromQuery] Guid subscriptionId, CancellationToken ct)
    {
        if (subscriptionId == Guid.Empty)
            return this.BadRequestProblem("An exact subscription is required.", ProblemTypes.ValidationFailed);

        var overview = HttpContext.RequestServices.GetService<SecureNowPostureOverview>();
        return overview is null ? NotFound() : Ok(await overview.ReadAsync(subscriptionId, ct));
    }
}
