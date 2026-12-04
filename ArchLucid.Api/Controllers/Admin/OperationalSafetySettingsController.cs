using System.Text.Json.Serialization;

using ArchLucid.Api.ProblemDetails;
using ArchLucid.Application.Common;
using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Authorization;
using ArchLucid.Host.Core.ProblemDetails;

using Asp.Versioning;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArchLucid.Api.Controllers.Admin;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record OperationalSafetySettingsUpdate(string ExpectedRevision, OperationalSafetyPolicy Policy);

/// <summary>Manage governed operational constraints for the current tenant and project, without granting execution authority.</summary>
[ApiController]
[ApiVersion("1.0")]
[Authorize(Policy = ArchLucidPolicies.AdminAuthority)]
[Route("v{version:apiVersion}/admin/settings/operational-safety")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Tags("Settings")]
public sealed class OperationalSafetySettingsController(
    OperationalSafetyPolicySettings settings, IActorContext actor) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(OperationalSafetySettingsView), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetAsync([FromQuery] string? serviceId, CancellationToken ct)
    {
        if (serviceId is not null && !OperationalSafetyPolicyRules.IsValidServiceId(serviceId))
            return this.BadRequestProblem("Select a valid service ID or omit it to read the project default.", ProblemTypes.ValidationFailed);

        return Ok(await settings.ReadAsync(serviceId, ct));
    }

    [HttpPut]
    [MutatingAuditExcluded(nameof(OperationalSafetyPolicySettings) +
        " commits the required scoped policy audit and the setting together in the same transaction.")]
    [ProducesResponseType(typeof(OperationalSafetySettingsWriteResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> PutAsync(
        [FromQuery] string? serviceId, [FromBody] OperationalSafetySettingsUpdate request, CancellationToken ct)
    {
        var result = await settings.ReplaceAsync(serviceId, request.ExpectedRevision, request.Policy, actor.GetActorId(), ct);
        return result.Status switch
        {
            OperationalSafetySettingsWriteStatus.Saved => Ok(result),
            OperationalSafetySettingsWriteStatus.Invalid => this.BadRequestProblem(string.Join(", ", result.Errors), ProblemTypes.ValidationFailed),
            OperationalSafetySettingsWriteStatus.Outdated => this.ConflictProblem(
                "The override changed. Read its current revision before replacing it.", ProblemTypes.Conflict),
            _ => Problem(statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "Durable operational safety settings are not available."),
        };
    }
}
