namespace ArchLucid.Notifications;

/// <summary>Delivers Slack/Teams ChatOps notices when a governance approval request is submitted.</summary>
public interface IGovernanceApprovalSubmittedChatOpsHook
{
    Task NotifyAsync(GovernanceApprovalSubmittedChatOpsNotice notice, CancellationToken cancellationToken);
}