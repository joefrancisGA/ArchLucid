namespace ArchLucid.Core.InfraEvidence.OperatorDecisionFollowUp;

/// <summary>FND-225 — read-only combined-risk case projection with explicit evidence links between findings.</summary>
public static class EvidenceLinkedCombinedRiskCase
{
    public const string StatusConfirmed = "confirmed-case";
    public const string StatusUnsupported = "unsupported-combination";
    public const string StatusPartial = "partial-evidence";
    public const string StatusResolvedMember = "member-resolved";

    public sealed record FindingMember(
        string FindingId,
        string Theme,
        string Severity,
        string Disposition,
        bool Resolved);

    public sealed record EvidenceLink(
        string LinkId,
        string FromFindingId,
        string ToFindingId,
        string Fact,
        bool Supported);

    public sealed record View(
        string CaseId,
        string Status,
        IReadOnlyList<FindingMember> Members,
        IReadOnlyList<EvidenceLink> Links,
        string CombinedRiskSummary,
        string SuggestedFirstAction,
        string ClosureTest,
        IReadOnlyList<string> UnresolvedMembers,
        IReadOnlyList<string> Limitations);

    public static View? TryBuild(
        string caseId,
        IReadOnlyList<FindingMember> members,
        IReadOnlyList<EvidenceLink> links,
        string? authorizedOwner = null)
    {
        ArgumentNullException.ThrowIfNull(members);
        ArgumentNullException.ThrowIfNull(links);

        if (members.Count < 2)
            return null;

        List<EvidenceLink> supported = links.Where(link => link.Supported).ToList();
        if (supported.Count == 0)
        {
            return new(caseId, StatusUnsupported, members, links,
                "Findings are not grouped because no supported connecting evidence was supplied.",
                "Review findings independently.",
                "Apply each finding's evidence-based closure test separately.",
                members.Select(member => member.FindingId).ToList(),
                ["Co-location or equal severity alone is not evidence of combined risk."]);
        }

        HashSet<string> memberIds = members.Select(member => member.FindingId).ToHashSet(StringComparer.Ordinal);
        if (supported.Any(link => !memberIds.Contains(link.FromFindingId) || !memberIds.Contains(link.ToFindingId)))
        {
            return new(caseId, StatusUnsupported, members, links,
                "Cross-scope or foreign finding relationships cannot form a combined-risk case.",
                "Resolve scope before combining risk.",
                "Each finding retains its own closure test.",
                members.Select(member => member.FindingId).ToList(),
                ["All linked findings must stay within the authorized case membership."]);
        }

        List<string> unresolved = members.Where(member => !member.Resolved).Select(member => member.FindingId).ToList();
        if (unresolved.Count == 0)
        {
            return new(caseId, StatusResolvedMember, members, supported,
                "All members are resolved individually; combined risk is not automatically closed.",
                "Confirm combined exposure is absent on a fresh authorized capture.",
                "Residual combined exposure must be evidenced separately from member disposition.",
                [],
                ["Closing one member does not resolve the combined-risk indication."]);
        }

        string status = unresolved.Count == members.Count ? StatusConfirmed : StatusPartial;
        string ownerSuffix = string.IsNullOrWhiteSpace(authorizedOwner) ? string.Empty : $" Owner: {authorizedOwner}.";

        return new(
            caseId,
            status,
            members,
            supported,
            $"Supported combined-risk case links {supported.Count} evidentiary fact(s) across {members.Count} findings.{ownerSuffix}",
            "Address the shared ingress exposure path first using the linked causal evidence.",
            "Combined risk closes only when both modeled exposure and sensitive-data dependency are evidenced as addressed.",
            unresolved,
            ["Original finding IDs, severities and dispositions remain unchanged."]);
    }
}