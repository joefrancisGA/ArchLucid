using ArchLucid.Contracts.Risk;
using ArchLucid.KnowledgeGraph.WafTradeoff;

namespace ArchLucid.Decisioning.Risk;

internal static class TradeoffReversibilityCalculator
{
    public static ReversibilityClass Compute(
        ManifestTradeoffScanContext scanContext,
        WafTradeoffCatalogEntry catalogEntry)
    {
        ArgumentNullException.ThrowIfNull(scanContext);
        ArgumentNullException.ThrowIfNull(catalogEntry);

        int maxFanIn = 0;

        foreach (ManifestTradeoffComponentDependencies component in scanContext.ComponentDependencies)
        {
            if (catalogEntry.DetectionSignatures.Any(signature =>
                    component.Text.Contains(signature, StringComparison.OrdinalIgnoreCase)))
            {
                maxFanIn = Math.Max(maxFanIn, component.FanIn);
            }
        }

        ReversibilityClass computed = maxFanIn switch
        {
            >= 5 => ReversibilityClass.OneWayDoor,
            >= 2 => ReversibilityClass.Costly,
            _ => ReversibilityClass.Reversible,
        };

        return MaxRestrictiveness(computed, catalogEntry.DefaultReversibility);
    }

    private static ReversibilityClass MaxRestrictiveness(ReversibilityClass left, ReversibilityClass right) =>
        (int)left >= (int)right ? left : right;
}
