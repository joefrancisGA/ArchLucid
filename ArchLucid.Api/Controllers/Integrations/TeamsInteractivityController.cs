using ArchLucid.Api.Http;
using ArchLucid.Api.ProblemDetails;
using ArchLucid.Api.Security;
using ArchLucid.Application.Governance;
using ArchLucid.Core.Audit;
using ArchLucid.Notifications;

using Asp.Versioning;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace ArchLucid.Api.Controllers.Integrations;

/// <summary>
///     Receives Microsoft Teams governance card <c>HttpPOST</c> actions protected by short-lived HMAC tokens.
/// </summary>
[AllowAnonymous]
[AllowUnscopedRoute]
[ApiController]
[ApiVersion("1.0")]
[Route("v{version:apiVersion}/integrations/webhooks/teams")]
[EnableRateLimiting("fixed")]
public sealed class TeamsInteractivityController(
    IGovernanceWorkflowService workflowService,
    IAuditService auditService,
    IOptionsMonitor<ChatOpsIncomingWebhooksOptions> chatOpsOptions,
    TimeProvider timeProvider,
    ILogger<TeamsInteractivityController> logger) : ControllerBase
{
    private const string TeamsActorName = "teams-interactive";

    private readonly IGovernanceWorkflowService _workflowService =
        workflowService ?? throw new ArgumentNullException(nameof(workflowService));

    private readonly IAuditService _auditService =
        auditService ?? throw new ArgumentNullException(nameof(auditService));

    private readonly IOptionsMonitor<ChatOpsIncomingWebhooksOptions> _chatOpsOptions =
        chatOpsOptions ?? throw new ArgumentNullException(nameof(chatOpsOptions));

    private readonly TimeProvider _timeProvider =
        timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));

    private readonly ILogger<TeamsInteractivityController> _logger =
        logger ?? throw new ArgumentNullException(nameof(logger));

    [HttpPost("interactivity")]
    [Consumes("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status413PayloadTooLarge)]
    public async Task<IActionResult> HandleInteractivity(CancellationToken ct = default)
    {
        string? signingSecret = _chatOpsOptions.CurrentValue.TeamsActionSigningSecret;

        if (string.IsNullOrWhiteSpace(signingSecret))
        {
            _logger.LogWarning("Teams interactivity request rejected because TeamsActionSigningSecret is not configured.");

            return Unauthorized();
        }

        InboundWebhookBoundedBodyReadResult bodyRead = await InboundWebhookBoundedBodyReader
            .ReadUtf8Async(Request, InboundWebhookBodyLimits.DefaultMaxUtf8Bytes, ct)
            .ConfigureAwait(false);

        if (!bodyRead.Succeeded)
        {
            return this.PayloadTooLargeProblem(
                "Teams interactivity payload exceeds maximum size.",
                ProblemTypes.RequestPayloadTooLarge);
        }

        string rawBody = bodyRead.Body!;

        TeamsGovernanceInteractivityRequest? request;

        try
        {
            request = System.Text.Json.JsonSerializer.Deserialize<TeamsGovernanceInteractivityRequest>(
                rawBody,
                new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }
        catch (System.Text.Json.JsonException)
        {
            return this.BadRequestProblem(
                "The Teams interactivity callback body was not valid JSON.",
                ProblemTypes.ValidationFailed);
        }

        string token = request?.Token ?? string.Empty;

        if (string.IsNullOrWhiteSpace(token))
            return this.BadRequestProblem(
                "The Teams interactivity callback is missing a token.",
                ProblemTypes.ValidationFailed);

        if (!ChatOpsTeamsGovernanceActionToken.TryValidate(
                signingSecret,
                token,
                _timeProvider,
                out ChatOpsTeamsGovernanceActionClaims claims))
        {
            _logger.LogWarning("Teams interactivity request failed token verification.");

            return Unauthorized();
        }

        await ProcessActionAsync(claims.Action, claims.ApprovalRequestId, ct);

        await _auditService.LogAsync(
            new AuditEvent
            {
                EventType = AuditEventTypes.GovernanceTeamsInteractivityDispatched,
                DataJson = System.Text.Json.JsonSerializer.Serialize(new
                {
                    action = claims.Action,
                    approvalRequestId = claims.ApprovalRequestId,
                }),
            },
            ct);

        return Ok();
    }

    private async Task ProcessActionAsync(string action, string approvalRequestId, CancellationToken ct)
    {
        if (string.Equals(action, ChatOpsTeamsGovernanceActionKinds.Approve, StringComparison.Ordinal))
        {
            await ProcessApproveAsync(approvalRequestId, ct);

            return;
        }

        if (string.Equals(action, ChatOpsTeamsGovernanceActionKinds.Reject, StringComparison.Ordinal))
        {
            await ProcessRejectAsync(approvalRequestId, ct);

            return;
        }

        if (string.Equals(action, ChatOpsTeamsGovernanceActionKinds.RequestChanges, StringComparison.Ordinal))
        {
            await ProcessRequestChangesAsync(approvalRequestId, ct);

            return;
        }

        _logger.LogWarning(
            "Teams interactivity: unknown action '{Action}' for approval request '{ApprovalRequestId}'.",
            action,
            approvalRequestId);
    }

    private async Task ProcessApproveAsync(string approvalRequestId, CancellationToken ct)
    {
        try
        {
            await _workflowService.ApproveAsync(
                approvalRequestId,
                reviewedBy: TeamsActorName,
                reviewedByActorKey: TeamsActorName,
                reviewComment: "Approved via Microsoft Teams interactive action.",
                cancellationToken: ct);

            await _auditService.LogAsync(
                new AuditEvent
                {
                    EventType = AuditEventTypes.GovernanceApprovalApproved,
                    DataJson = System.Text.Json.JsonSerializer.Serialize(new
                    {
                        source = "teams_interactivity",
                        approvalRequestId
                    })
                },
                ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex,
                "Teams interactivity: approve failed for approval request '{ApprovalRequestId}'.",
                approvalRequestId);
        }
    }

    private async Task ProcessRejectAsync(string approvalRequestId, CancellationToken ct)
    {
        try
        {
            await _workflowService.RejectAsync(
                approvalRequestId,
                reviewedBy: TeamsActorName,
                reviewedByActorKey: TeamsActorName,
                reviewComment: "Rejected via Microsoft Teams interactive action.",
                cancellationToken: ct);

            await _auditService.LogAsync(
                new AuditEvent
                {
                    EventType = AuditEventTypes.GovernanceApprovalRejected,
                    DataJson = System.Text.Json.JsonSerializer.Serialize(new
                    {
                        source = "teams_interactivity",
                        approvalRequestId
                    })
                },
                ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex,
                "Teams interactivity: reject failed for approval request '{ApprovalRequestId}'.",
                approvalRequestId);
        }
    }

    private async Task ProcessRequestChangesAsync(string approvalRequestId, CancellationToken ct)
    {
        try
        {
            await _workflowService.RequestChangesAsync(
                approvalRequestId,
                reviewedBy: TeamsActorName,
                reviewedByActorKey: TeamsActorName,
                reviewComment: "Changes requested via Microsoft Teams interactive action.",
                cancellationToken: ct);

            await _auditService.LogAsync(
                new AuditEvent
                {
                    EventType = AuditEventTypes.GovernanceApprovalChangesRequested,
                    DataJson = System.Text.Json.JsonSerializer.Serialize(new
                    {
                        source = "teams_interactivity",
                        approvalRequestId
                    })
                },
                ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex,
                "Teams interactivity: request-changes failed for approval request '{ApprovalRequestId}'.",
                approvalRequestId);
        }
    }
}