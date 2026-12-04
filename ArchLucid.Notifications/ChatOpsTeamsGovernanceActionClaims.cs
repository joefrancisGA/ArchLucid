namespace ArchLucid.Notifications;

/// <summary>Validated claims from a Teams governance action token.</summary>
public sealed class ChatOpsTeamsGovernanceActionClaims
{
    public required string ApprovalRequestId
    {
        get;
        init;
    }

    public required string Action
    {
        get;
        init;
    }

    public long ExpiresUnixSeconds
    {
        get;
        init;
    }
}