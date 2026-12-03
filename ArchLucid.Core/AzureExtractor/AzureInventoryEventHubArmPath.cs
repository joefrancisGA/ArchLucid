namespace ArchLucid.Core.AzureExtractor;

/// <summary>
///     Parses Event Hub namespace and child hub ARM ids for diagram endpoint retargeting (MB-EH).
/// </summary>
public static class AzureInventoryEventHubArmPath
{
    private const string NamespaceSegment = "/providers/Microsoft.EventHub/namespaces/";
    private const string EventHubsSegment = "/eventhubs/";

    public static bool TryGetEventHubName(string armResourceId, out string hubName)
    {
        return TryParseChildHub(armResourceId, out _, out _, out hubName);
    }

    public static bool TryGetNamespaceId(string armResourceId, out string namespaceId)
    {
        namespaceId = string.Empty;

        if (!TryParseChildHub(armResourceId, out string normalized, out int childSegmentIndex, out _))
        {
            return false;
        }

        namespaceId = normalized[..childSegmentIndex];

        return true;
    }

    public static bool IsEventHubNamespaceOrChild(string armResourceId)
    {
        if (string.IsNullOrWhiteSpace(armResourceId))
        {
            return false;
        }

        return armResourceId.Contains(NamespaceSegment, StringComparison.OrdinalIgnoreCase);
    }

    private static bool TryParseChildHub(
        string armResourceId,
        out string normalized,
        out int childSegmentIndex,
        out string hubName)
    {
        normalized = string.Empty;
        childSegmentIndex = -1;
        hubName = string.Empty;

        if (string.IsNullOrWhiteSpace(armResourceId))
        {
            return false;
        }

        normalized = armResourceId.Trim();
        int namespaceSegmentIndex = normalized.IndexOf(NamespaceSegment, StringComparison.OrdinalIgnoreCase);

        if (namespaceSegmentIndex < 0)
        {
            return false;
        }

        int namespaceNameIndex = namespaceSegmentIndex + NamespaceSegment.Length;
        childSegmentIndex = normalized.IndexOf('/', namespaceNameIndex);

        // Only the immediate child of the namespace is a hub. An earlier segment can be a resource-group name.
        if (childSegmentIndex <= namespaceNameIndex
            || !normalized.AsSpan(childSegmentIndex).StartsWith(EventHubsSegment, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        string remainder = normalized[(childSegmentIndex + EventHubsSegment.Length)..];
        int slashIndex = remainder.IndexOf('/');
        hubName = slashIndex < 0 ? remainder : remainder[..slashIndex];

        return !string.IsNullOrWhiteSpace(hubName);
    }
}
