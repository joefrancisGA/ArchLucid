using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.InfraEvidence;

namespace ArchLucid.Application.Architecture;

/// <summary>Projects FND-148 graph-preview definite cases onto portfolio compare contracts.</summary>
internal static class SystemicRootCausePortfolioConcentrationContingencyDeltaBinder
{
    internal static List<SystemicRootCausePortfolioConcentrationContingencyDelta> Bind(
        OperationalDependencyConcentrationGraphPreviewResponse? graphPreview,
        IReadOnlyList<string> secondOrderAdvisoryGaps)
    {
        List<SystemicRootCausePortfolioConcentrationContingencyDelta> deltas = [];

        if (graphPreview?.Preview?.Cases is { Count: > 0 } cases)
        {
            foreach (OperationalDependencyConcentrationPreviewCase row in cases)
            {
                if (row.DefiniteNewCriticalOutages.Count == 0)
                {
                    continue;
                }

                deltas.Add(new SystemicRootCausePortfolioConcentrationContingencyDelta
                {
                    UnavailableDependencyIds = row.UnavailableDependencyIds.Order(StringComparer.Ordinal).ToList(),
                    DefiniteNewCriticalOutages = row.DefiniteNewCriticalOutages.Order(StringComparer.Ordinal).ToList(),
                });
            }
        }

        if (deltas.Count > 0)
        {
            return OrderDeltas(deltas);
        }

        foreach (string gap in secondOrderAdvisoryGaps)
        {
            if (!gap.StartsWith("concentration_definite:", StringComparison.Ordinal))
            {
                continue;
            }

            string[] tokens = gap.Split(':', 3, StringSplitOptions.None);

            if (tokens.Length != 3)
            {
                continue;
            }

            List<string> unavailable = tokens[1]
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Order(StringComparer.Ordinal)
                .ToList();

            List<string> outages = tokens[2]
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Order(StringComparer.Ordinal)
                .ToList();

            if (unavailable.Count == 0 || outages.Count == 0)
            {
                continue;
            }

            deltas.Add(new SystemicRootCausePortfolioConcentrationContingencyDelta
            {
                UnavailableDependencyIds = unavailable,
                DefiniteNewCriticalOutages = outages,
            });
        }

        return OrderDeltas(deltas);
    }

    private static List<SystemicRootCausePortfolioConcentrationContingencyDelta> OrderDeltas(
        List<SystemicRootCausePortfolioConcentrationContingencyDelta> deltas) =>
        deltas
            .OrderBy(static row => string.Join(',', row.UnavailableDependencyIds), StringComparer.Ordinal)
            .ThenBy(static row => string.Join(',', row.DefiniteNewCriticalOutages), StringComparer.Ordinal)
            .ToList();
}