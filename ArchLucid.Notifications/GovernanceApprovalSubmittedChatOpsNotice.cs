namespace ArchLucid.Notifications;

/// <summary>Payload for ChatOps delivery when a governance approval request is submitted.</summary>
public sealed class GovernanceApprovalSubmittedChatOpsNotice
{
    public required Guid TenantId
    {
        get;
        init;
    }

    public required Guid WorkspaceId
    {
        get;
        init;
    }

    public required Guid ProjectId
    {
        get;
        init;
    }

    public required string ApprovalRequestId
    {
        get;
        init;
    }

    public required string RunId
    {
        get;
        init;
    }

    public string? SourceEnvironment
    {
        get;
        init;
    }

    public string? TargetEnvironment
    {
        get;
        init;
    }

    public string? RequestedBy
    {
        get;
        init;
    }
}