using ArchLucid.Contracts.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

/// <summary>Thin proposed-vs-observed SecureNow path comparison slice (TB-2412).</summary>
public static class ProposedStateWhatIfPlanner
{
    public static ProposedStateWhatIfResult ComparePathCounts(
        int observedSecureNowPathCount,
        int proposedSecureNowPathCount,
        string changedPremise,
        string? limitation = null)
    {
        if (observedSecureNowPathCount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(observedSecureNowPathCount));
        }

        if (proposedSecureNowPathCount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(proposedSecureNowPathCount));
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(changedPremise);

        ProposedStateWhatIfDimensionDelta delta = new()
        {
            Dimension = "SecureNowPathCount",
            ObservedPathCount = observedSecureNowPathCount,
            ProposedPathCount = proposedSecureNowPathCount,
            ChangedPremise = changedPremise.Trim(),
            Limitation = string.IsNullOrWhiteSpace(limitation) ? string.Empty : limitation.Trim(),
        };

        return new ProposedStateWhatIfResult { Deltas = [delta] };
    }
}