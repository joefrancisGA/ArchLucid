using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Manifest;

namespace ArchLucid.Application.Governance.AgenticAiMcp;

/// <summary>Read-only helpers over <see cref="GoldenManifest"/> fields used by AI-06 manifest proof.</summary>
public static class AgenticAiMcpGoldenManifestSurface
{
    public static bool HasServiceWithPurpose(GoldenManifest manifest)
    {
        ArgumentNullException.ThrowIfNull(manifest);

        foreach (ManifestService service in manifest.Services)
        {
            if (!string.IsNullOrWhiteSpace(service.Purpose))
                return true;
        }

        return false;
    }

    public static bool HasServiceTags(GoldenManifest manifest)
    {
        ArgumentNullException.ThrowIfNull(manifest);

        foreach (ManifestService service in manifest.Services)
        {
            if (service.Tags is { Count: > 0 })
                return true;
        }

        return false;
    }

    /// <summary>True when any service tag value mentions agentic tool/MCP surface vocabulary.</summary>
    public static bool HasServiceTagsWithAgenticLexeme(GoldenManifest manifest)
    {
        ArgumentNullException.ThrowIfNull(manifest);

        foreach (ManifestService service in manifest.Services)
        {
            if (service.Tags is null)
                continue;

            foreach (string tag in service.Tags)
            {
                if (ContainsAgenticInventoryLexeme(tag))
                    return true;
            }
        }

        return false;
    }

    /// <summary>True when any <see cref="ManifestService.ServiceName"/> mentions agentic tool/MCP vocabulary.</summary>
    public static bool HasServiceNameWithAgenticLexeme(GoldenManifest manifest)
    {
        ArgumentNullException.ThrowIfNull(manifest);

        foreach (ManifestService service in manifest.Services)
        {
            if (ContainsAgenticInventoryLexeme(service.ServiceName))
                return true;
        }

        return false;
    }

    public static bool HasToolLikeRelationship(GoldenManifest manifest)
    {
        ArgumentNullException.ThrowIfNull(manifest);

        foreach (ManifestRelationship relationship in manifest.Relationships)
        {
            if (relationship.RelationshipType is RelationshipType.Calls
                or RelationshipType.AuthenticatesWith
                or RelationshipType.InvokesTool)
            {
                return true;
            }

            if (ContainsToolLexeme(relationship.Description))
                return true;
        }

        return false;
    }

    public static bool HasNonEmptyChangeDescription(GoldenManifest manifest)
    {
        ArgumentNullException.ThrowIfNull(manifest);

        return !string.IsNullOrWhiteSpace(manifest.Metadata.ChangeDescription);
    }

    public static bool HasRequiredControls(GoldenManifest manifest)
    {
        ArgumentNullException.ThrowIfNull(manifest);

        return manifest.Governance.RequiredControls is { Count: > 0 };
    }

    public static bool HasPolicyConstraints(GoldenManifest manifest)
    {
        ArgumentNullException.ThrowIfNull(manifest);

        return manifest.Governance.PolicyConstraints is { Count: > 0 };
    }

    public static bool RequiredControlsContainAny(GoldenManifest manifest, IReadOnlyList<string> needles)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        ArgumentNullException.ThrowIfNull(needles);

        return AnyControlContains(manifest.Governance.RequiredControls, needles);
    }

    public static bool PolicyConstraintsContainAny(GoldenManifest manifest, IReadOnlyList<string> needles)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        ArgumentNullException.ThrowIfNull(needles);

        return AnyControlContains(manifest.Governance.PolicyConstraints, needles);
    }

    public static bool TagsOrChangeDescriptionContain(GoldenManifest manifest, string needle)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        ArgumentException.ThrowIfNullOrWhiteSpace(needle);

        foreach (ManifestService service in manifest.Services)
        {
            if (service.Tags is null)
                continue;

            foreach (string tag in service.Tags)
            {
                if (ContainsIgnoreCase(tag, needle))
                    return true;
            }
        }

        return ContainsIgnoreCase(manifest.Metadata.ChangeDescription, needle);
    }

    public static bool ChangeDescriptionOrConstraintsMention(GoldenManifest manifest, IReadOnlyList<string> needles)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        ArgumentNullException.ThrowIfNull(needles);

        string change = manifest.Metadata.ChangeDescription ?? string.Empty;

        foreach (string needle in needles)
        {
            if (ContainsIgnoreCase(change, needle))
                return true;
        }

        return PolicyConstraintsContainAny(manifest, needles);
    }

    private static bool AnyControlContains(IReadOnlyList<string>? controls, IReadOnlyList<string> needles)
    {
        if (controls is null || controls.Count == 0)
            return false;

        foreach (string control in controls)
        {
            foreach (string needle in needles)
            {
                if (ContainsIgnoreCase(control, needle))
                    return true;
            }
        }

        return false;
    }

    private static bool ContainsToolLexeme(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return false;

        return ContainsIgnoreCase(text, "tool")
            || ContainsIgnoreCase(text, "mcp")
            || ContainsIgnoreCase(text, "plugin");
    }

    private static bool ContainsAgenticInventoryLexeme(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return false;

        if (ContainsToolLexeme(text))
            return true;

        return ContainsIgnoreCase(text, "agent")
            || ContainsIgnoreCase(text, "orchestrat");
    }

    private static bool ContainsIgnoreCase(string? haystack, string needle)
    {
        if (string.IsNullOrWhiteSpace(haystack))
            return false;

        return haystack.Contains(needle, StringComparison.OrdinalIgnoreCase);
    }
}