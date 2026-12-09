using ArchLucid.Contracts.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

/// <summary>
///     Filters and orders FND-157 evidence-acquisition candidates. Does not equate information gain with
///     security benefit or invent calibrated utilities.
/// </summary>
public static class EvidenceAcquisitionCandidatePlanner
{
    public static IReadOnlyList<EvidenceAcquisitionInvestigationCandidate> SelectForScope(
        IReadOnlyList<EvidenceAcquisitionInvestigationCandidate> candidates,
        string scopeKey,
        DateTimeOffset utcNow,
        IReadOnlySet<string>? completedProbeIds = null)
    {
        ArgumentNullException.ThrowIfNull(candidates);

        if (string.IsNullOrWhiteSpace(scopeKey))
        {
            throw new ArgumentException("Scope key is required.", nameof(scopeKey));
        }

        HashSet<string> completed = completedProbeIds is null
            ? new HashSet<string>(StringComparer.Ordinal)
            : new HashSet<string>(completedProbeIds, StringComparer.Ordinal);

        List<EvidenceAcquisitionInvestigationCandidate> eligible = [];

        foreach (EvidenceAcquisitionInvestigationCandidate candidate in candidates)
        {
            if (candidate is null || string.IsNullOrWhiteSpace(candidate.CandidateId))
            {
                continue;
            }

            if (!string.Equals(candidate.ScopeKey, scopeKey, StringComparison.Ordinal))
            {
                continue;
            }

            if (IsStale(candidate, utcNow))
            {
                continue;
            }

            if (!PrerequisitesSatisfied(candidate, completed))
            {
                continue;
            }

            eligible.Add(candidate);
        }

        return DeduplicateRedundant(eligible)
            .OrderByDescending(c => MarginalValueSortKey(c).tier)
            .ThenByDescending(c => MarginalValueSortKey(c).score)
            .ThenByDescending(c => c.MarginalUnresolvedHighSeverityCount)
            .ThenByDescending(c => c.OpenAssertionCount)
            .ThenBy(c => c.CandidateId, StringComparer.Ordinal)
            .ToList();
    }

    public static EvidenceAcquisitionInvestigationCandidate FromInformationGain(
        InformationGainInvestigationCandidate source,
        string candidateId,
        string scopeKey,
        EvidenceAcquisitionMarginalValue marginalValue,
        string evidenceProvenance)
    {
        ArgumentNullException.ThrowIfNull(source);

        return new EvidenceAcquisitionInvestigationCandidate
        {
            CandidateId = candidateId,
            HypothesisKey = source.HypothesisKey,
            EvidenceQuestion = source.EvidenceQuestion,
            ScopeKey = scopeKey,
            EvidenceProvenance = evidenceProvenance,
            MarginalValue = marginalValue,
            OpenAssertionCount = source.OpenAssertionCount,
            MarginalUnresolvedHighSeverityCount = source.MarginalUnresolvedHighSeverityCount,
        };
    }

    private static bool IsStale(EvidenceAcquisitionInvestigationCandidate candidate, DateTimeOffset utcNow)
    {
        if (candidate.StaleAfterUtc is not DateTimeOffset staleAfter)
        {
            return false;
        }

        return utcNow >= staleAfter;
    }

    private static bool PrerequisitesSatisfied(
        EvidenceAcquisitionInvestigationCandidate candidate,
        IReadOnlySet<string> completedProbeIds)
    {
        if (candidate.PrerequisiteProbeIds.Count == 0)
        {
            return true;
        }

        return candidate.PrerequisiteProbeIds.All(completedProbeIds.Contains);
    }

    private static IEnumerable<EvidenceAcquisitionInvestigationCandidate> DeduplicateRedundant(
        IReadOnlyList<EvidenceAcquisitionInvestigationCandidate> candidates)
    {
        HashSet<string> seen = new(StringComparer.Ordinal);

        foreach (EvidenceAcquisitionInvestigationCandidate candidate in candidates)
        {
            string key = candidate.HypothesisKey + "\0" + candidate.EvidenceQuestion;
            if (seen.Add(key))
            {
                yield return candidate;
            }
        }
    }

    private static (int tier, decimal score) MarginalValueSortKey(EvidenceAcquisitionInvestigationCandidate candidate)
    {
        EvidenceAcquisitionMarginalValue value = candidate.MarginalValue;

        if (value.Kind == EvidenceAcquisitionValueKind.CalibratedDecisionLossReduction
            && value.CalibratedDecisionLossReduction is decimal calibrated)
        {
            return (2, calibrated);
        }

        return (1, value.OrdinalRank);
    }
}