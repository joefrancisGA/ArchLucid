namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

/// <summary>Snapshot resources that may receive information from an AI workload (FND-189).</summary>
public static class AiEgressDestinationClassifier
{
    public static bool IsEgressDestination(string? resourceType)
    {
        if (string.IsNullOrWhiteSpace(resourceType))
        {
            return false;
        }

        if (resourceType.Contains("Microsoft.CognitiveServices/accounts", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (resourceType.Contains("Microsoft.Search/searchServices", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (resourceType.Contains("Microsoft.OperationalInsights/workspaces", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (resourceType.Contains("Microsoft.Insights/components", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return resourceType.Contains("Microsoft.Cdn/profiles", StringComparison.OrdinalIgnoreCase)
            && resourceType.Contains("endpoints", StringComparison.OrdinalIgnoreCase);
    }

    public static string ResolveDestinationLabel(string? resourceType, string assetNodeId)
    {
        if (resourceType?.Contains("Microsoft.CognitiveServices/accounts", StringComparison.OrdinalIgnoreCase) == true)
        {
            return "inference endpoint";
        }

        if (resourceType?.Contains("Microsoft.Search/searchServices", StringComparison.OrdinalIgnoreCase) == true)
        {
            return "AI Search index";
        }

        if (resourceType?.Contains("Microsoft.OperationalInsights/workspaces", StringComparison.OrdinalIgnoreCase) == true)
        {
            return "logging workspace";
        }

        if (resourceType?.Contains("Microsoft.Insights/components", StringComparison.OrdinalIgnoreCase) == true)
        {
            return "application insights telemetry sink";
        }

        int lastSlash = assetNodeId.LastIndexOf('/');

        return lastSlash >= 0 ? assetNodeId[(lastSlash + 1)..] : assetNodeId;
    }
}