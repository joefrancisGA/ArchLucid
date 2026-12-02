using ArchLucid.Contracts.Common;

namespace ArchLucid.Contracts.Requests;

/// <summary>TB-2322 / robustness #7: fail-closed when cloud target and selected policy packs disagree.</summary>
public static class PolicyPackCloudTargetMismatchEvaluator
{
    public const string GenericMismatchMessage =
        "Selected policy packs may not match the stated cloud target. Adjust packs or cloud target before starting.";

    public static string? Evaluate(CloudProvider cloudProvider, IReadOnlyList<string>? policyReferences)
    {
        if (policyReferences is null || policyReferences.Count == 0)
            return null;

        if (policyReferences.Any(static reference => reference is null))
            return "Selected policy references must not contain null entries.";

        List<string> refs = policyReferences
            .Select(static reference => reference.Trim().ToLowerInvariant())
            .Where(static reference => reference.Length > 0)
            .ToList();

        if (refs.Count == 0)
            return null;

        bool mentionsAzurePack = refs.Exists(static reference => reference.Contains("azure", StringComparison.Ordinal));

        bool mentionsAwsPack = refs.Exists(static reference => reference.Contains("aws", StringComparison.Ordinal));
        bool mentionsGcpPack = refs.Exists(static reference =>
            reference.Contains("gcp", StringComparison.Ordinal)
            || reference.Contains("google", StringComparison.Ordinal));

        if (cloudProvider == CloudProvider.None && (mentionsAzurePack || mentionsAwsPack || mentionsGcpPack))
        {
            return "Cloud-specific policy packs are selected while the architecture is cloud-neutral.";
        }

        string? targetLabel = cloudProvider switch
        {
            CloudProvider.Azure when !mentionsAzurePack => "Azure",
            CloudProvider.Aws when !mentionsAwsPack => "AWS",
            CloudProvider.Gcp when !mentionsGcpPack => "Google Cloud",
            _ => null,
        };

        if (targetLabel is null)
            return null;

        // Keep the UI's diagnostic order and only add blocks for recognized provider ID shapes.
        string? mismatchedLabel = mentionsAzurePack ? "Azure"
            : refs.Exists(static reference => HasProviderPackId(reference, "aws")) ? "AWS"
            : refs.Exists(static reference => HasProviderPackId(reference, "gcp")) ? "Google Cloud"
            : null;

        return mismatchedLabel is null
            ? null
            : $"{mismatchedLabel}-focused policy packs are selected while the cloud target is {targetLabel}.";
    }

    private static bool HasProviderPackId(string reference, string provider)
    {
        ReadOnlySpan<char> packId = reference.AsSpan();
        const string cisPrefix = "cis-";

        if (packId.StartsWith(cisPrefix, StringComparison.Ordinal))
            packId = packId[cisPrefix.Length..];

        return packId.StartsWith(provider, StringComparison.Ordinal)
            && (packId.Length == provider.Length || packId[provider.Length] is '-' or '@');
    }
}
