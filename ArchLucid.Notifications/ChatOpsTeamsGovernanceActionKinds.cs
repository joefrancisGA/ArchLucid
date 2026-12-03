namespace ArchLucid.Notifications;

/// <summary>Action discriminator values embedded in Teams governance HMAC tokens.</summary>
public static class ChatOpsTeamsGovernanceActionKinds
{
    public const string Approve = "approve";
    public const string Reject = "reject";
    public const string RequestChanges = "request_changes";
}