namespace ArchLucid.Integrations.AzureExtractor;

/// <summary>
///     Merges type-scoped ARM list payloads onto subscription index rows by normalized ARM id (IE-RF-03).
/// </summary>
internal static class HostedAzureArmResourceRecordMerger
{
    public static IReadOnlyList<HostedAzureArmResourceRecord> MergeByResourceId(
        IReadOnlyList<HostedAzureArmResourceRecord> indexResources,
        IReadOnlyList<HostedAzureArmResourceRecord> typedListResources)
    {
        ArgumentNullException.ThrowIfNull(indexResources);
        ArgumentNullException.ThrowIfNull(typedListResources);

        if (typedListResources.Count == 0)
        {
            return indexResources;
        }

        Dictionary<string, HostedAzureArmResourceRecord> merged =
            new(indexResources.Count, StringComparer.OrdinalIgnoreCase);

        // The provider index can include overlapping observations across pages.
        // Coalesce those rows just like typed observations instead of aborting the entire enrichment.
        foreach (HostedAzureArmResourceRecord indexResource in indexResources)
            MergeInto(merged, indexResource);

        foreach (HostedAzureArmResourceRecord typedResource in typedListResources)
            MergeInto(merged, typedResource);

        return merged.Values.ToList();
    }

    private static void MergeInto(
        Dictionary<string, HostedAzureArmResourceRecord> merged,
        HostedAzureArmResourceRecord observation)
    {
        string normalizedId = NormalizeId(observation.ResourceId);
        merged[normalizedId] = merged.TryGetValue(normalizedId, out HostedAzureArmResourceRecord? existing)
            ? MergeRecords(existing, observation)
            : observation;
    }

    private static HostedAzureArmResourceRecord MergeRecords(
        HostedAzureArmResourceRecord indexRecord,
        HostedAzureArmResourceRecord typedRecord)
    {
        Dictionary<string, object?> properties = new(StringComparer.OrdinalIgnoreCase);

        if (indexRecord.Properties is not null)
        {
            foreach (KeyValuePair<string, object?> property in indexRecord.Properties)
            {
                properties[property.Key] = property.Value;
            }
        }

        if (typedRecord.Properties is not null)
        {
            foreach (KeyValuePair<string, object?> property in typedRecord.Properties)
            {
                properties[property.Key] = property.Value;
            }
        }

        return indexRecord with { Properties = properties };
    }

    private static string NormalizeId(string resourceId)
    {
        return resourceId.Trim().ToLowerInvariant();
    }
}
