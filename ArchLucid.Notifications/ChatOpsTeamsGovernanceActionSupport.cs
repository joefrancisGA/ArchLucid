namespace ArchLucid.Notifications;

/// <summary>Shared rules for when Teams governance cards may include interactive actions.</summary>
public static class ChatOpsTeamsGovernanceActionSupport
{
    public static bool CanEmitActionableCard(ChatOpsIncomingWebhooksOptions options, ChatOpsWebhookMessage message)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(message);

        if (string.IsNullOrWhiteSpace(message.ApprovalRequestId))
            return false;

        if (string.IsNullOrWhiteSpace(options.TeamsActionSigningSecret))
            return false;

        return ChatOpsWebhookAbsoluteUriValidator.TryValidateHttpsAbsoluteUri(
            options.TeamsGovernanceInteractivityCallbackAbsoluteUri,
            out _);
    }
}