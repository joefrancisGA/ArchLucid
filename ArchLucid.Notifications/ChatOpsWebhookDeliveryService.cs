using Microsoft.Extensions.Options;

namespace ArchLucid.Notifications;

/// <inheritdoc cref="IChatOpsWebhookDeliveryService" />
public sealed class ChatOpsWebhookDeliveryService(
    IWebhookPoster webhookPoster,
    IOptionsMonitor<ChatOpsIncomingWebhooksOptions> incomingWebhooksOptions,
    TimeProvider timeProvider) : IChatOpsWebhookDeliveryService
{
    private readonly IWebhookPoster _webhookPoster =
        webhookPoster ?? throw new ArgumentNullException(nameof(webhookPoster));

    private readonly IOptionsMonitor<ChatOpsIncomingWebhooksOptions> _incomingWebhooksOptions =
        incomingWebhooksOptions ?? throw new ArgumentNullException(nameof(incomingWebhooksOptions));

    private readonly TimeProvider _timeProvider =
        timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));

    /// <inheritdoc />
    public Task DeliverAsync(
        ChatOpsWebhookTarget target,
        string webhookAbsoluteUri,
        ChatOpsWebhookMessage message,
        CancellationToken cancellationToken,
        WebhookPostOptions? webhookPostOptions = null)
    {
        ArgumentNullException.ThrowIfNull(message);

        string deliveryUri = ChatOpsWebhookAbsoluteUriValidator.ResolveHttpsDeliveryUriOrThrow(
            webhookAbsoluteUri,
            nameof(webhookAbsoluteUri));

        ChatOpsIncomingWebhooksOptions options = _incomingWebhooksOptions.CurrentValue;
        object body = BuildBody(target, message, options);

        return _webhookPoster.PostJsonAsync(
            deliveryUri,
            body,
            cancellationToken,
            webhookPostOptions);
    }

    private object BuildBody(ChatOpsWebhookTarget target, ChatOpsWebhookMessage message, ChatOpsIncomingWebhooksOptions options)
    {
        if (target is ChatOpsWebhookTarget.Slack)
        {
            if (!string.IsNullOrWhiteSpace(message.ApprovalRequestId))
            {
                return ChatOpsIncomingWebhookBodies.ForSlackWithGovernanceActions(message, message.ApprovalRequestId);
            }

            return ChatOpsIncomingWebhookBodies.ForSlack(message);
        }

        if (target is ChatOpsWebhookTarget.Teams)
        {
            if (ChatOpsTeamsGovernanceActionSupport.CanEmitActionableCard(options, message)
                && TryBuildTeamsGovernanceTokens(options, message.ApprovalRequestId!, out string approve, out string reject, out string requestChanges)
                && ChatOpsWebhookAbsoluteUriValidator.TryValidateHttpsAbsoluteUri(
                    options.TeamsGovernanceInteractivityCallbackAbsoluteUri,
                    out string callbackUri))
            {
                return ChatOpsIncomingWebhookBodies.ForTeamsWithGovernanceActions(
                    message,
                    callbackUri,
                    approve,
                    reject,
                    requestChanges);
            }

            return ChatOpsIncomingWebhookBodies.ForTeams(message);
        }

        throw new ArgumentOutOfRangeException(nameof(target));
    }

    private bool TryBuildTeamsGovernanceTokens(
        ChatOpsIncomingWebhooksOptions options,
        string approvalRequestId,
        out string approveToken,
        out string rejectToken,
        out string requestChangesToken)
    {
        approveToken = string.Empty;
        rejectToken = string.Empty;
        requestChangesToken = string.Empty;

        string? secret = options.TeamsActionSigningSecret;

        if (string.IsNullOrWhiteSpace(secret))
            return false;

        if (!ChatOpsTeamsGovernanceActionToken.TryCreate(
                secret,
                ChatOpsTeamsGovernanceActionKinds.Approve,
                approvalRequestId,
                _timeProvider,
                out approveToken))
        {
            return false;
        }

        if (!ChatOpsTeamsGovernanceActionToken.TryCreate(
                secret,
                ChatOpsTeamsGovernanceActionKinds.Reject,
                approvalRequestId,
                _timeProvider,
                out rejectToken))
        {
            return false;
        }

        return ChatOpsTeamsGovernanceActionToken.TryCreate(
            secret,
            ChatOpsTeamsGovernanceActionKinds.RequestChanges,
            approvalRequestId,
            _timeProvider,
            out requestChangesToken);
    }
}