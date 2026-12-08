using ArchLucid.Core.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

/// <summary>FND-190 copy: human-declared untrusted content steering an identity with reach.</summary>
public static class AiDeclaredInfluenceExposureNarrative
{
    public static string AugmentTitle(string title, IReadOnlyDictionary<string, string?>? metadata)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);

        if (!HasDeclaredInfluenceExposure(metadata))
        {
            return title;
        }

        if (title.StartsWith("Declared influence exposure:", StringComparison.OrdinalIgnoreCase))
        {
            return title;
        }

        return $"Declared influence exposure: {title}";
    }

    public static string AugmentDescription(string description, IReadOnlyDictionary<string, string?>? metadata)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(description);

        if (!HasDeclaredInfluenceExposure(metadata))
        {
            return description;
        }

        string? sourceLabel = metadata?.TryGetValue(
            SecureNowArchitectConstants.AiDeclaredInfluenceSourceLabelMetadataKey,
            out string? label) == true
            ? label
            : null;

        string sourcePhrase = string.IsNullOrWhiteSpace(sourceLabel)
            ? "a human-declared untrusted content source"
            : $"human-declared untrusted content source \"{sourceLabel.Trim()}\"";

        string prefix =
            $"Operators asserted that {sourcePhrase} may influence this AI workload. " +
            "This is not evidence that the content is safe — absence of an active assertion means influence is unknown, not trusted. ";

        if (description.StartsWith(prefix, StringComparison.Ordinal))
        {
            return description;
        }

        return prefix + description;
    }

    private static bool HasDeclaredInfluenceExposure(IReadOnlyDictionary<string, string?>? metadata)
    {
        if (metadata is null)
        {
            return false;
        }

        return metadata.TryGetValue(SecureNowArchitectConstants.AiDeclaredInfluenceExposureMetadataKey, out string? flag)
               && string.Equals(flag, "true", StringComparison.OrdinalIgnoreCase);
    }
}