using System.Net;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ArchLucid.Notifications;

/// <inheritdoc cref="IGovernanceApprovalSubmittedChatOpsHook" />
public sealed class GovernanceApprovalSubmittedChatOpsHook(
    IChatOpsWebhookDeliveryService chatOpsWebhookDeliveryService,
    IOptionsMonitor<ChatOpsIncomingWebhooksOptions> incomingWebhooksOptions,
    ILogger<GovernanceApprovalSubmittedChatOpsHook> logger) : IGovernanceApprovalSubmittedChatOpsHook
{
    private readonly IChatOpsWebhookDeliveryService _chatOpsWebhookDeliveryService =
        chatOpsWebhookDeliveryService ?? throw new ArgumentNullException(nameof(chatOpsWebhookDeliveryService));

    private readonly IOptionsMonitor<ChatOpsIncomingWebhooksOptions> _incomingWebhooksOptions =
        incomingWebhooksOptions ?? throw new ArgumentNullException(nameof(incomingWebhooksOptions));

    private readonly ILogger<GovernanceApprovalSubmittedChatOpsHook> _logger =
        logger ?? throw new ArgumentNullException(nameof(logger));

    /// <inheritdoc />
    public async Task NotifyAsync(GovernanceApprovalSubmittedChatOpsNotice notice, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(notice);

        ChatOpsIncomingWebhooksOptions options = _incomingWebhooksOptions.CurrentValue;

        ChatOpsWebhookMessage message = BuildMessage(notice);

        WebhookPostOptions telemetry = new()
        {
            EventType = "chatOps.governanceApproval.submitted",
            TenantId = notice.TenantId,
            DispatchEventId = Guid.TryParse(notice.ApprovalRequestId, out Guid approvalGuid) ? approvalGuid : notice.TenantId,
            CorrelationId = notice.ApprovalRequestId,
        };

        bool slackAttempted = false;
        bool slackSucceeded = false;
        bool teamsAttempted = false;
        bool teamsSucceeded = false;

        Task slackTask =
            DeliverIfEnabledAsync(
                ChatOpsWebhookTarget.Slack,
                enabled: options.SlackNotifyOnGovernanceApprovalSubmitted,
                rawUri: options.SlackIncomingWebhookAbsoluteUri,
                message,
                telemetry,
                attempted => slackAttempted = attempted,
                succeeded => slackSucceeded = succeeded,
                cancellationToken);

        Task teamsTask =
            DeliverIfEnabledAsync(
                ChatOpsWebhookTarget.Teams,
                enabled: options.TeamsNotifyOnGovernanceApprovalSubmitted,
                rawUri: options.TeamsIncomingWebhookAbsoluteUri,
                message,
                telemetry,
                attempted => teamsAttempted = attempted,
                succeeded => teamsSucceeded = succeeded,
                cancellationToken);

        await Task.WhenAll(slackTask, teamsTask).ConfigureAwait(false);

        if ((slackAttempted && !slackSucceeded && (!teamsAttempted || !teamsSucceeded))
            || (teamsAttempted && !teamsSucceeded && (!slackAttempted || !slackSucceeded)))
        {
            throw new InvalidOperationException("Governance approval submitted ChatOps delivery failed for all enabled targets.");
        }
    }

    private async Task DeliverIfEnabledAsync(
        ChatOpsWebhookTarget target,
        bool enabled,
        string? rawUri,
        ChatOpsWebhookMessage message,
        WebhookPostOptions telemetry,
        Action<bool> markAttempted,
        Action<bool> markSucceeded,
        CancellationToken cancellationToken)
    {
        if (!enabled)
            return;

        if (!ChatOpsWebhookAbsoluteUriValidator.TryValidateHttpsAbsoluteUri(rawUri, out string deliveryUri))
            return;

        markAttempted(true);

        try
        {
            ChatOpsWebhookMessage deliveryMessage = AdaptMessageForTarget(target, message);

            await _chatOpsWebhookDeliveryService
                .DeliverAsync(target, deliveryUri, deliveryMessage, cancellationToken, telemetry)
                .ConfigureAwait(false);

            markSucceeded(true);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Governance approval submitted ChatOps {Target} webhook delivery failed.", target.ToString());
            markSucceeded(false);
        }
    }

    private static ChatOpsWebhookMessage BuildMessage(GovernanceApprovalSubmittedChatOpsNotice notice)
    {
        string environments = string.Join(
            " → ",
            new[] { notice.SourceEnvironment, notice.TargetEnvironment }.Where(s => !string.IsNullOrWhiteSpace(s)));

        string body = string.IsNullOrWhiteSpace(environments)
            ? "A governance approval request is ready for review."
            : FormattableString.Invariant($"Promotion path: {environments}");

        string? requester = notice.RequestedBy?.Trim();

        return new ChatOpsWebhookMessage
        {
            Title = "Governance approval requested",
            SupportingParagraph = string.IsNullOrWhiteSpace(requester) ? null : FormattableString.Invariant($"Requested by {requester}"),
            Body = body,
            ApprovalRequestId = notice.ApprovalRequestId,
        };
    }

    private static ChatOpsWebhookMessage AdaptMessageForTarget(ChatOpsWebhookTarget target, ChatOpsWebhookMessage message)
    {
        if (target is ChatOpsWebhookTarget.Slack)
        {
            return new ChatOpsWebhookMessage
            {
                Title = message.Title,
                SupportingParagraph = message.SupportingParagraph,
                Body = ChatOpsSlackMrkdwnEscaper.EscapeFormattingMetacharacters(message.Body),
                SeverityLabel = message.SeverityLabel,
                ApprovalRequestId = message.ApprovalRequestId,
            };
        }

        if (target is ChatOpsWebhookTarget.Teams)
        {
            return new ChatOpsWebhookMessage
            {
                Title = message.Title,
                SupportingParagraph = string.IsNullOrWhiteSpace(message.SupportingParagraph)
                    ? message.SupportingParagraph
                    : WebUtility.HtmlEncode(message.SupportingParagraph),
                Body = WebUtility.HtmlEncode(message.Body),
                SeverityLabel = message.SeverityLabel,
                ApprovalRequestId = message.ApprovalRequestId,
            };
        }

        throw new ArgumentOutOfRangeException(nameof(target));
    }
}