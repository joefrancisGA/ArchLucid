namespace ArchLucid.Integrations.AzureExtractor;

/// <summary>
///     Resolves a Reader GET api-version for a resource type using existing type-list descriptors.
/// </summary>
internal static class HostedAzureArmResourceReaderGetApiVersionResolver
{
    private const string DefaultApiVersion = "2021-04-01";

    internal static string Resolve(string resourceType)
    {
        if (HostedAzureArmTypeListDescriptorRegistry.TryGet(resourceType, out HostedAzureArmTypeListDescriptor descriptor))
        {
            string? fromDescriptor = TryExtractApiVersion(descriptor.RelativePath);

            if (!string.IsNullOrWhiteSpace(fromDescriptor))
            {
                return fromDescriptor;
            }
        }

        string normalized = resourceType.Trim();

        int slash = normalized.LastIndexOf('/');

        if (slash > 0)
        {
            string parentType = normalized[..slash];

            if (HostedAzureArmTypeListDescriptorRegistry.TryGet(parentType, out HostedAzureArmTypeListDescriptor parentDescriptor))
            {
                string? fromParent = TryExtractApiVersion(parentDescriptor.RelativePath);

                if (!string.IsNullOrWhiteSpace(fromParent))
                {
                    return fromParent;
                }
            }
        }

        return DefaultApiVersion;
    }

    private static string? TryExtractApiVersion(string relativePath)
    {
        const string prefix = "api-version=";
        int index = relativePath.IndexOf(prefix, StringComparison.OrdinalIgnoreCase);

        if (index < 0)
        {
            return null;
        }

        string remainder = relativePath[(index + prefix.Length)..];
        int end = remainder.IndexOf('&');

        if (end >= 0)
        {
            remainder = remainder[..end];
        }

        return string.IsNullOrWhiteSpace(remainder) ? null : remainder.Trim();
    }
}