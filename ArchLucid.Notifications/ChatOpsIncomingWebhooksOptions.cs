namespace ArchLucid.Notifications;

/// <summary>
///     Optional Slack / Teams incoming webhook destinations for lifecycle ChatOps notices. Prefer Azure Key Vault
///     references (or encrypted tenant-side storage) rather than plaintext URLs for production.
/// </summary>
/// <seealso cref="AuthorityRunCommittedChatOpsHook"/>
public sealed class ChatOpsIncomingWebhooksOptions
{
    public const string SectionName = "ChatOpsIncomingWebhooks";

    /// <summary>
    ///     When true together with <see cref="SlackIncomingWebhookAbsoluteUri"/>, notifies Slack after a committed authority
    ///     run completes.
    /// </summary>
    public bool SlackNotifyOnAuthorityRunCompleted
    {
        get;
        set;
    }

    /// <summary>HTTPS incoming webhook URL (Slack).</summary>
    public string? SlackIncomingWebhookAbsoluteUri
    {
        get;
        set;
    }

    /// <summary>
    ///     When true together with <see cref="TeamsIncomingWebhookAbsoluteUri"/>, notifies Teams after a committed
    ///     authority run completes.
    /// </summary>
    public bool TeamsNotifyOnAuthorityRunCompleted
    {
        get;
        set;
    }

    /// <summary>HTTPS incoming webhook URL (Microsoft Teams connector).</summary>
    public string? TeamsIncomingWebhookAbsoluteUri
    {
        get;
        set;
    }

    /// <summary>
    ///     Slack App signing secret (used to verify HMAC-SHA256 signatures on inbound interactivity callbacks).
    ///     Configure via Azure Key Vault reference for production. When absent, the interactivity endpoint rejects
    ///     all inbound requests.
    /// </summary>
    public string? SlackSigningSecret
    {
        get;
        set;
    }

    /// <summary>
    ///     When true together with <see cref="TeamsIncomingWebhookAbsoluteUri"/>, notifies Teams when a governance
    ///     approval request is submitted.
    /// </summary>
    public bool TeamsNotifyOnGovernanceApprovalSubmitted
    {
        get;
        set;
    }

    /// <summary>
    ///     When true together with <see cref="SlackIncomingWebhookAbsoluteUri"/>, notifies Slack when a governance
    ///     approval request is submitted.
    /// </summary>
    public bool SlackNotifyOnGovernanceApprovalSubmitted
    {
        get;
        set;
    }

    /// <summary>
    ///     Signing secret for short-lived HMAC tokens on inbound Teams governance actions. When absent, outbound Teams
    ///     cards omit action buttons and the interactivity endpoint rejects all requests.
    /// </summary>
    public string? TeamsActionSigningSecret
    {
        get;
        set;
    }

    /// <summary>
    ///     Public HTTPS callback URL for Teams governance card <c>HttpPOST</c> actions (ArchLucid API route).
    /// </summary>
    public string? TeamsGovernanceInteractivityCallbackAbsoluteUri
    {
        get;
        set;
    }
}
