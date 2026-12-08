namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

/// <summary>Retrieval stores for AI workloads (FND-188).</summary>
public static class AiRetrievalStoreResourceMatcher
{
    public static bool IsRetrievalStoreResourceType(string? resourceType)
    {
        if (string.IsNullOrWhiteSpace(resourceType))
        {
            return false;
        }

        return resourceType.Equals("Microsoft.Search/searchServices", StringComparison.OrdinalIgnoreCase)
            || resourceType.Equals("Microsoft.Storage/storageAccounts", StringComparison.OrdinalIgnoreCase);
    }
}