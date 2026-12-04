using ArchLucid.Contracts.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

/// <summary>
///     Orders next evidence questions by marginal ability to change open hypotheses (TB-2414). Does not multiply
///     severity and confidence into one ordinal score.
/// </summary>
public static class InformationGainInvestigationOrderPlanner
{
    public static IReadOnlyList<InformationGainInvestigationCandidate> Order(
        IReadOnlyList<InformationGainInvestigationCandidate> candidates)
    {
        ArgumentNullException.ThrowIfNull(candidates);

        return candidates
            .Where(c => c is not null && !string.IsNullOrWhiteSpace(c.HypothesisKey))
            .OrderByDescending(c => c.MarginalUnresolvedHighSeverityCount)
            .ThenByDescending(c => c.OpenAssertionCount)
            .ThenBy(c => c.HypothesisKey, StringComparer.Ordinal)
            .ThenBy(c => c.EvidenceQuestion, StringComparer.Ordinal)
            .ToList();
    }
}