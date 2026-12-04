namespace ArchLucid.Contracts.Governance;

public static class GovernanceApprovalStatus
{
    public const string Draft = "Draft";
    public const string Submitted = "Submitted";
    public const string Approved = "Approved";

    /// <summary>Reviewer asked for remediation before approval can proceed.</summary>
    public const string ChangesRequested = "ChangesRequested";

    public const string Rejected = "Rejected";
    public const string Promoted = "Promoted";
    public const string Activated = "Activated";
}
