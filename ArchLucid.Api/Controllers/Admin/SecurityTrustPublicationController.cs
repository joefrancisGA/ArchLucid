using System.Globalization;
using System.Security.Claims;
using System.Text.Json;

using ArchLucid.Api.Http;
using ArchLucid.Api.ProblemDetails;
using ArchLucid.Contracts.Trust;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Authorization;
using ArchLucid.Core.Scoping;

using Asp.Versioning;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ArchLucid.Api.Controllers.Admin;

/// <summary>
///     Records publication of a procurement-facing security assessment (emits
///     <see cref="AuditEventTypes.SecurityAssessmentPublished" />).
/// </summary>
[ApiController]
[Authorize(Policy = ArchLucidPolicies.AdminAuthority)]
[ApiVersion("1.0")]
[Route("v{version:apiVersion}/admin/security-trust")]
public sealed class SecurityTrustPublicationController(
    IAuditService auditService,
    IScopeContextProvider scopeContextProvider,
    ILogger<SecurityTrustPublicationController> logger) : ControllerBase
{
    private readonly IAuditService _auditService =
        auditService ?? throw new ArgumentNullException(nameof(auditService));

    private readonly IScopeContextProvider _scopeContextProvider =
        scopeContextProvider ?? throw new ArgumentNullException(nameof(scopeContextProvider));

    private readonly ILogger<SecurityTrustPublicationController> _logger =
        logger ?? throw new ArgumentNullException(nameof(logger));

    /// <summary>Append a durable audit row marking the assessment as published for trust-center and SIEM consumers.</summary>
    [HttpPost("publications")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(Microsoft.AspNetCore.Mvc.ProblemDetails), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> PublishAsync(
        [FromBody] SecurityAssessmentPublicationRequest? body,
        CancellationToken cancellationToken)
    {
        if (body is null)
            return this.BadRequestProblem("Request body is required.", ProblemTypes.RequestBodyRequired);

        if (string.IsNullOrWhiteSpace(body.AssessmentCode))
            return this.BadRequestProblem("AssessmentCode is required.", ProblemTypes.ValidationFailed);

        if (!UnicodeTextValidation.IsValidUnicodeText(body.AssessmentCode))
        {
            return this.BadRequestProblem(
                "AssessmentCode must not contain invalid Unicode surrogate pairs.",
                ProblemTypes.ValidationFailed);
        }

        if (string.IsNullOrWhiteSpace(body.SummaryReference))
            return this.BadRequestProblem("SummaryReference is required.", ProblemTypes.ValidationFailed);

        if (!UnicodeTextValidation.IsValidUnicodeText(body.SummaryReference))
        {
            return this.BadRequestProblem(
                "SummaryReference must not contain invalid Unicode surrogate pairs.",
                ProblemTypes.ValidationFailed);
        }

        if (body.AssessorDisplayName is { } assessorDisplayName
            && !UnicodeTextValidation.IsValidUnicodeText(assessorDisplayName))
        {
            return this.BadRequestProblem(
                "AssessorDisplayName must not contain invalid Unicode surrogate pairs.",
                ProblemTypes.ValidationFailed);
        }

        string? publishedOn = string.IsNullOrWhiteSpace(body.PublishedOn) ? null : body.PublishedOn.Trim();

        if (publishedOn is not null
            && !DateOnly.TryParseExact(publishedOn, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
        {
            return this.BadRequestProblem("PublishedOn must be a calendar date (YYYY-MM-DD).",
                ProblemTypes.ValidationFailed);
        }

        string payload = JsonSerializer.Serialize(
            new
            {
                assessmentCode = body.AssessmentCode.Trim(),
                summaryReference = body.SummaryReference.Trim(),
                assessorDisplayName = body.AssessorDisplayName?.Trim(),
                publishedOn
            });

        ScopeContext scope = _scopeContextProvider.GetCurrentScope();
        string actorId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? User.Identity?.Name
            ?? "unknown";
        string actorName = User.Identity?.Name ?? actorId;
        AuditEvent publication = scope.CreateAuditEvent(
            AuditEventTypes.SecurityAssessmentPublished,
            actorId,
            actorName,
            payload);
        publication.ExplicitActor = true;

        // Stable operation label — AssessmentCode stays in audit DataJson only (cardinality).
        await DurableAuditLogRetry.LogOrThrowAsync(
            ct => _auditService.LogAsync(publication, ct),
            _logger,
            AuditEventTypes.SecurityAssessmentPublished,
            cancellationToken,
            auditEventTypeForMetrics: AuditEventTypes.SecurityAssessmentPublished);

        return NoContent();
    }
}
