using ArchLucid.Core.Scoping;

namespace ArchLucid.Application.Replay.Historical.Campaigns;

/// <summary>
/// Read-side projection of a bounded, authorized set of sealed comparisons. A comparison
/// alone does not establish that its predecessor is the output of a previous correction.
/// The caller supplies that content digest from the authorized source binding.
/// </summary>
internal static class HistoricalCorrectionChainProjection
{
    private const int MaximumLinks = 32;
    internal enum State { OriginalOnly, Resolved, Ambiguous, Unverified }

    internal sealed record Link(ProjectScopeKey Scope, string PredecessorContentSha256,
        HistoricalCampaignCoordinator.CorrectionComparison Comparison);
    internal sealed record View(Guid Original, Guid? Latest, State Status, IReadOnlyList<Link> History);

    internal static View Project(ProjectScopeKey scope, Guid original, string originalContentSha256,
        IReadOnlyList<Link> authorizedLinks, bool coverageComplete)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(authorizedLinks);
        var history = new List<Link>();
        View Result(State status, Guid? latest = null) => new(original, latest, status, history.AsReadOnly());
        if (!coverageComplete || original == Guid.Empty || !IsDigest(originalContentSha256))
            return Result(State.Unverified);

        var scopedLinks = authorizedLinks.Where(link => link.Scope == scope).ToList();
        if (scopedLinks.Count > MaximumLinks)
            return Result(State.Unverified);

        var remaining = scopedLinks
            .ToLookup(link => link.Comparison.OriginalAssessmentId);
        var visited = new HashSet<Guid> { original };
        Guid next = original;
        string pinnedContent = originalContentSha256;
        while (true)
        {
            var candidates = remaining[next].Where(link => link.Comparison.IsApprovedSuccessor)
                // Avoid relying on record/reference equality for de-duplication; use stable identifiers instead.
                // Repeated deliveries may collapse only when the complete sealed binding agrees.
                // Reusing the same approval ID for a different digest must not select whichever row came first.
                .GroupBy(link => new
                {
                    link.Comparison.VerifiedCorrectionReference,
                    link.Comparison.SupersessionApprovalId,
                    Predecessor = link.PredecessorContentSha256?.ToUpperInvariant(),
                    Descriptor = link.Comparison.OriginalDescriptorSha256?.ToUpperInvariant(),
                    Output = link.Comparison.CorrectedOutputSha256?.ToUpperInvariant(),
                    link.Comparison.CorrectedImage,
                })
                .Select(group => group.First())
                .Take(2)
                .ToArray();
            if (candidates.Length == 0)
                return history.Count == 0 ? Result(State.OriginalOnly) : Result(State.Resolved, next);
            if (candidates.Length != 1)
                return Result(State.Ambiguous);
 
            var link = candidates[0];
            var receipt = link.Comparison;
            if (receipt.SupersessionApprovalId == Guid.Empty || !IsDigest(link.PredecessorContentSha256)
                || !string.Equals(pinnedContent, link.PredecessorContentSha256, StringComparison.OrdinalIgnoreCase)
                || !IsDigest(receipt.OriginalDescriptorSha256) || !IsDigest(receipt.CorrectedOutputSha256)
                || receipt.VerifiedCorrectionReference == Guid.Empty || !visited.Add(receipt.VerifiedCorrectionReference))
                return Result(State.Unverified);

            history.Add(link);
            next = receipt.VerifiedCorrectionReference;
            pinnedContent = receipt.CorrectedOutputSha256;
        }
    }

    private static bool IsDigest(string? value) => value is { Length: 64 } && value.All(Uri.IsHexDigit);
}
