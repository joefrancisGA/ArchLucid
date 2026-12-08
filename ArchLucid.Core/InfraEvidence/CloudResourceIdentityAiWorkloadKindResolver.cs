namespace ArchLucid.Core.InfraEvidence;

/// <summary>Persists and surfaces explorer wire names for Azure AI workload identity (FND-185 optional column).</summary>
public static class CloudResourceIdentityAiWorkloadKindResolver
{
    public static string? ClassifyWireName(string? resourceType)
    {
        if (string.IsNullOrWhiteSpace(resourceType))
        {
            return null;
        }

        if (!AzureAiWorkloadClassifier.TryClassify(resourceType, out AzureAiWorkloadKind kind))
        {
            return null;
        }

        return AzureAiWorkloadKindWireNames.FromKind(kind);
    }

    public static string? ResolveForExplorer(string? persistedKind, string? resourceType)
    {
        if (!string.IsNullOrWhiteSpace(persistedKind))
        {
            return persistedKind.Trim();
        }

        return ClassifyWireName(resourceType);
    }

    public static string? MergeOnUpsert(string? existingKind, string? incomingKind, string? resourceTypeForClassify)
    {
        if (!string.IsNullOrWhiteSpace(incomingKind))
        {
            return incomingKind.Trim();
        }

        string? classified = ClassifyWireName(resourceTypeForClassify);

        if (!string.IsNullOrWhiteSpace(classified))
        {
            return classified;
        }

        if (!string.IsNullOrWhiteSpace(existingKind))
        {
            return existingKind.Trim();
        }

        return null;
    }
}