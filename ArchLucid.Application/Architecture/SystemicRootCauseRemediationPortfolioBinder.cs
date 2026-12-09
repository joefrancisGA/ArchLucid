using ArchLucid.Application.InfraEvidence.RemediationPortfolio;
using ArchLucid.Contracts.Architecture;

namespace ArchLucid.Application.Architecture;

/// <summary>FND-143 slice 2 — bind reviewed portfolio causes/actions to systemic layer options by finding overlap.</summary>
public static class SystemicRootCauseRemediationPortfolioBinder
{
    public static void Apply(
        SystemicRootCauseRemediationAdvisoryResponse response,
        RemediationPortfolioProposal proposal,
        string reviewedProposalSha256)
    {
        ArgumentNullException.ThrowIfNull(response);
        ArgumentNullException.ThrowIfNull(proposal);

        if (string.IsNullOrWhiteSpace(reviewedProposalSha256))
        {
            throw new ArgumentException("Reviewed proposal digest is required.", nameof(reviewedProposalSha256));
        }

        Dictionary<Guid, PortfolioCauseProposal> causesByKey = proposal.Causes
            .Where(static row => row.FindingIds.Count > 0)
            .ToDictionary(static row => row.Key);

        Dictionary<Guid, PortfolioActionProposal> actionsByKey = proposal.Actions
            .Where(static row => row.FindingIds.Count > 0)
            .ToDictionary(static row => row.Key);

        foreach (SystemicRootCauseRemediationLayerOption option in response.LayerOptions)
        {
            HashSet<string> findingIds = option.AffectedFindingIds
                .Where(static id => !string.IsNullOrWhiteSpace(id))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            HashSet<Guid> findingGuids = option.AffectedFindingIds
                .Select(static id => Guid.TryParse(id, out Guid parsed) ? parsed : Guid.Empty)
                .Where(static id => id != Guid.Empty)
                .ToHashSet();

            if (findingIds.Count == 0 && findingGuids.Count == 0)
            {
                continue;
            }

            List<string> causeKeys = [];
            List<string> actionKeys = [];
            HashSet<string> evidenceSha = new(StringComparer.OrdinalIgnoreCase);

            foreach (PortfolioCauseProposal cause in causesByKey.Values)
            {
                if (!cause.FindingIds.Any(id =>
                        findingGuids.Contains(id) || findingIds.Contains(id.ToString("D"))))
                {
                    continue;
                }

                causeKeys.Add(cause.Key.ToString("D"));
                CollectEvidence(cause.Evidence, evidenceSha);
            }

            foreach (PortfolioActionProposal action in actionsByKey.Values)
            {
                if (!action.FindingIds.Any(id =>
                        findingGuids.Contains(id) || findingIds.Contains(id.ToString("D"))))
                {
                    continue;
                }

                actionKeys.Add(action.Key.ToString("D"));
                CollectEvidence(action.Evidence, evidenceSha);
            }

            option.LinkedPortfolioCauseKeys = causeKeys.Order(StringComparer.Ordinal).ToList();
            option.LinkedPortfolioActionKeys = actionKeys.Order(StringComparer.Ordinal).ToList();
            option.PortfolioEvidenceSha256 = evidenceSha.Order(StringComparer.Ordinal).ToList();
        }

        response.ReviewedPortfolioProposalSha256 = reviewedProposalSha256.Trim();
    }

    private static void CollectEvidence(IReadOnlyList<PortfolioEvidenceReference> evidence, ISet<string> sink)
    {
        foreach (PortfolioEvidenceReference reference in evidence)
        {
            if (!string.IsNullOrWhiteSpace(reference.Sha256))
            {
                sink.Add(reference.Sha256.Trim());
            }
        }
    }
}