using ArchLucid.Contracts.Architecture;

namespace ArchLucid.Application.Architecture;

/// <summary>Maps portfolio layer options onto bound cloud resource GUIDs (FND-149 per-option contingency slice).</summary>
internal sealed class SystemicRootCausePortfolioLayerOptionResourceBindingIndex
{
    private readonly Dictionary<string, HashSet<string>> _resourcesByLayerOption;

    private SystemicRootCausePortfolioLayerOptionResourceBindingIndex(
        Dictionary<string, HashSet<string>> resourcesByLayerOption)
    {
        _resourcesByLayerOption = resourcesByLayerOption;
    }

    internal static SystemicRootCausePortfolioLayerOptionResourceBindingIndex Build(
        SystemicRootCausePortfolioProposalBinding? binding)
    {
        Dictionary<string, HashSet<string>> map = new(StringComparer.Ordinal);

        if (binding is null)
        {
            return new SystemicRootCausePortfolioLayerOptionResourceBindingIndex(map);
        }

        foreach (SystemicRootCausePortfolioActionDraft action in binding.Actions)
        {
            if (string.IsNullOrWhiteSpace(action.LinkedLayerOptionId))
            {
                continue;
            }

            string layerOptionId = action.LinkedLayerOptionId.Trim();

            if (!map.TryGetValue(layerOptionId, out HashSet<string>? resources))
            {
                resources = new HashSet<string>(StringComparer.Ordinal);
                map[layerOptionId] = resources;
            }

            SecondOrderRiskPortfolioRecommendedActionResourceScope.AddResource(resources, action.TargetCloudResourceId);
        }

        return new SystemicRootCausePortfolioLayerOptionResourceBindingIndex(map);
    }

    internal bool HasDistinctResourceBindings()
    {
        HashSet<string> signatures = new(StringComparer.Ordinal);

        foreach (HashSet<string> resources in _resourcesByLayerOption.Values)
        {
            if (resources.Count == 0)
            {
                continue;
            }

            signatures.Add(string.Join(',', resources.Order(StringComparer.Ordinal)));

            if (signatures.Count >= 2)
            {
                return true;
            }
        }

        return false;
    }

    internal bool TryGetResourceKeys(string layerOptionId, out HashSet<string> resourceKeys)
    {
        if (string.IsNullOrWhiteSpace(layerOptionId))
        {
            resourceKeys = [];

            return false;
        }

        if (_resourcesByLayerOption.TryGetValue(layerOptionId.Trim(), out HashSet<string>? resources)
            && resources.Count > 0)
        {
            resourceKeys = resources;

            return true;
        }

        resourceKeys = [];

        return false;
    }
}