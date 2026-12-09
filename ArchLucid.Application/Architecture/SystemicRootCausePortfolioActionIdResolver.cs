using ArchLucid.Application.InfraEvidence.RemediationPortfolio;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.Architecture;

public static class SystemicRootCausePortfolioActionIdResolver
{
    public static async Task EnrichAsync(
        SystemicRootCausePortfolioProposalBinding binding,
        ProjectScopeKey scope,
        IOperationalSecurityFindingRepository findingRepository,
        IRemediationPatternMatchRepository matchRepository,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(binding);
        ArgumentNullException.ThrowIfNull(findingRepository);
        ArgumentNullException.ThrowIfNull(matchRepository);

        foreach (SystemicRootCausePortfolioActionDraft action in binding.Actions)
        {
            List<string> resolvedIds = [];

            foreach (string operationalFindingIdText in action.OperationalFindingIds)
            {
                if (!Guid.TryParse(operationalFindingIdText, out Guid findingId) || findingId == Guid.Empty)
                {
                    continue;
                }

                string? portfolioActionId = await TryResolvePortfolioActionIdAsync(
                        scope,
                        findingId,
                        action.ActionKind,
                        findingRepository,
                        matchRepository,
                        cancellationToken)
                    .ConfigureAwait(false);

                if (portfolioActionId is not null)
                {
                    resolvedIds.Add(portfolioActionId);
                }
            }

            resolvedIds = resolvedIds.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();
            action.ResolvedPortfolioActionIds = resolvedIds;

            if (resolvedIds.Count > 0)
            {
                action.BindingGaps = action.BindingGaps
                    .Where(static gap => !string.Equals(gap, "pattern_version_not_resolved", StringComparison.Ordinal))
                    .ToList();
            }
        }
    }

    public static List<SystemicRootCausePortfolioOptionActionBinding> BuildSuggestedCompareBindings(
        SystemicRootCausePortfolioProposalBinding binding,
        SystemicRootCauseRemediationAdvisoryResponse advisory)
    {
        ArgumentNullException.ThrowIfNull(binding);
        ArgumentNullException.ThrowIfNull(advisory);

        Dictionary<string, HashSet<string>> byLayerOption = new(StringComparer.Ordinal);

        foreach (SystemicRootCausePortfolioActionDraft action in binding.Actions)
        {
            if (string.IsNullOrWhiteSpace(action.LinkedLayerOptionId) || action.ResolvedPortfolioActionIds.Count == 0)
            {
                continue;
            }

            if (!byLayerOption.TryGetValue(action.LinkedLayerOptionId, out HashSet<string>? set))
            {
                set = new HashSet<string>(StringComparer.Ordinal);
                byLayerOption[action.LinkedLayerOptionId] = set;
            }

            foreach (string id in action.ResolvedPortfolioActionIds)
            {
                set.Add(id);
            }
        }

        List<SystemicRootCausePortfolioOptionActionBinding> suggested = [];

        foreach (SystemicRootCauseRemediationLayerOption option in advisory.LayerOptions
                     .OrderBy(static row => row.OptionId, StringComparer.Ordinal))
        {
            if (!byLayerOption.TryGetValue(option.OptionId, out HashSet<string>? actionIds) || actionIds.Count == 0)
            {
                continue;
            }

            suggested.Add(new SystemicRootCausePortfolioOptionActionBinding
            {
                LayerOptionId = option.OptionId,
                PortfolioActionIds = actionIds.Order(StringComparer.Ordinal).ToList(),
            });
        }

        return suggested;
    }

    private static async Task<string?> TryResolvePortfolioActionIdAsync(
        ProjectScopeKey scope,
        Guid findingId,
        string actionKind,
        IOperationalSecurityFindingRepository findingRepository,
        IRemediationPatternMatchRepository matchRepository,
        CancellationToken cancellationToken)
    {
        OperationalSecurityFindingRecord? finding =
            await findingRepository.TryGetByIdInScopeAsync(scope, findingId, cancellationToken).ConfigureAwait(false);

        if (finding?.CloudResourceId is not Guid targetResourceId || targetResourceId == Guid.Empty)
        {
            return null;
        }

        RemediationPatternMatchResultRecord? match =
            await matchRepository.TryGetActiveMatchInScopeAsync(scope, findingId, cancellationToken).ConfigureAwait(false);

        if (match is null || !match.IsActive || match.PatternId == Guid.Empty || match.VersionId == Guid.Empty)
        {
            return null;
        }

        string portfolioActionKind = string.Equals(actionKind, RemediationCausalLayerKind.SharedModule, StringComparison.Ordinal)
            ? RemediationCausalLayerKind.SharedModule
            : RemediationCausalLayerKind.Resource;

        return RemediationPortfolioGraphBuilder.ComputeStablePortfolioActionId(
            scope,
            portfolioActionKind,
            targetResourceId,
            match.PatternId,
            match.VersionId);
    }
}