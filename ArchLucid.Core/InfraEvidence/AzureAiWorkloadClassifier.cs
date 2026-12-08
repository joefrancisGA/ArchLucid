namespace ArchLucid.Core.InfraEvidence;

/// <summary>Tags parent Azure AI workload types on inventory rows (FND-185).</summary>
public static class AzureAiWorkloadClassifier
{
    public static bool TryClassify(string? resourceType, out AzureAiWorkloadKind kind)
    {
        kind = default;

        if (string.IsNullOrWhiteSpace(resourceType))
        {
            return false;
        }

        if (resourceType.Equals("Microsoft.CognitiveServices/accounts", StringComparison.OrdinalIgnoreCase))
        {
            kind = AzureAiWorkloadKind.CognitiveServicesAccount;

            return true;
        }

        if (resourceType.Equals("Microsoft.MachineLearningServices/workspaces", StringComparison.OrdinalIgnoreCase))
        {
            kind = AzureAiWorkloadKind.MachineLearningWorkspace;

            return true;
        }

        if (resourceType.Equals("Microsoft.Search/searchServices", StringComparison.OrdinalIgnoreCase))
        {
            kind = AzureAiWorkloadKind.AiSearchService;

            return true;
        }

        return false;
    }

    public static bool IsAiWorkloadResourceType(string? resourceType) => TryClassify(resourceType, out _);
}