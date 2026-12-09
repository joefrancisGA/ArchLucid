using ArchLucid.Application.InfraEvidence.RemediationPortfolio;
using ArchLucid.Contracts.Architecture;

namespace ArchLucid.Application.Architecture;

/// <summary>Links advisory layer options to independently reviewed portfolio causes (FND-143 slice 2).</summary>
public static class SystemicRootCauseRemediationPortfolioBinder
{
    public static void AttachPortfolioBindings(
        IList<SystemicRootCauseRemediationLayerOption> layerOptions,
        RemediationPortfolioProposal reviewedProposal,
        string reviewedProposalSha256)
    {
        ArgumentNullException.ThrowIfNull(layerOptions);
        ArgumentNullException.ThrowIfNull(reviewedProposal);
        if (string.IsNullOrWhiteSpace(reviewedProposalSha256))
        {
            throw new ArgumentException("A reviewed proposal digest is required.", nameof(reviewedProposalSha256));
        }

        foreach (SystemicRootCauseRemediationLayerOption option in layerOptions)
        {
            option.PortfolioLinkedCauseKeys.Clear();
            option.PortfolioEvidenceSha256Pins.Clear();

            HashSet<Guid> affected = ParseFindingGuids(option.AffectedFindingIds);
            if (affected.Count == 0)
            {
                continue;
            }

            foreach (PortfolioCauseProposal cause in reviewedProposal.Causes)
            {
                if (!cause.FindingIds.Any(findingId => affected.Contains(findingId)))
                {
                    continue;
                }

                option.PortfolioLinkedCauseKeys.Add(cause.Key.ToString("D"));
                foreach (PortfolioEvidenceReference evidence in cause.Evidence)
                {
                    if (!string.IsNullOrWhiteSpace(evidence.Sha256))
                    {
                        option.PortfolioEvidenceSha256Pins.Add(evidence.Sha256);
                    }
                }
            }

            option.PortfolioLinkedCauseKeys = option.PortfolioLinkedCauseKeys
                .Distinct(StringComparer.Ordinal)
                .Order(StringComparer.Ordinal)
                .ToList();
            option.PortfolioEvidenceSha256Pins = option.PortfolioEvidenceSha256Pins
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Order(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
    }

    private static HashSet<Guid> ParseFindingGuids(IReadOnlyList<string> findingIds)
    {
        HashSet<Guid> parsed = [];

        foreach (string findingId in findingIds)
        {
            if (Guid.TryParse(findingId, out Guid guid) && guid != Guid.Empty)
            {
                parsed.Add(guid);
            }
        }

        return parsed;
    }
}