using ArchLucid.Contracts.Manifest;

namespace ArchLucid.Application.Governance.AgenticAiMcp;

/// <summary>Evaluates curated <c>evidenceHints</c> paths against execute GoldenManifest fields.</summary>
public static class AgenticAiMcpGoldenManifestEvidenceHintsProbe
{
    public static bool SatisfiesAnyHint(GoldenManifest manifest, IReadOnlyList<string>? evidenceHints)
    {
        ArgumentNullException.ThrowIfNull(manifest);

        if (evidenceHints is not { Count: > 0 })
            return false;

        foreach (string hint in evidenceHints)
        {
            if (string.IsNullOrWhiteSpace(hint))
                continue;

            if (SatisfiesHint(manifest, hint.Trim()))
                return true;
        }

        return false;
    }

    private static bool SatisfiesHint(GoldenManifest manifest, string hintPath)
    {
        if (string.Equals(hintPath, "governance.RequiredControls", StringComparison.OrdinalIgnoreCase))
            return AgenticAiMcpGoldenManifestSurface.HasRequiredControls(manifest);

        if (string.Equals(hintPath, "governance.PolicyConstraints", StringComparison.OrdinalIgnoreCase))
            return AgenticAiMcpGoldenManifestSurface.HasPolicyConstraints(manifest);

        if (string.Equals(hintPath, "services[].Purpose", StringComparison.OrdinalIgnoreCase))
            return AgenticAiMcpGoldenManifestSurface.HasServiceWithPurpose(manifest);

        if (string.Equals(hintPath, "services[].ServiceName", StringComparison.OrdinalIgnoreCase))
            return HasAnyServiceName(manifest);

        if (string.Equals(hintPath, "services[].Tags", StringComparison.OrdinalIgnoreCase))
            return AgenticAiMcpGoldenManifestSurface.HasServiceTags(manifest);

        if (string.Equals(hintPath, "services[].Tags.agenticLexeme", StringComparison.OrdinalIgnoreCase))
            return AgenticAiMcpGoldenManifestSurface.HasServiceTagsWithAgenticLexeme(manifest);

        if (string.Equals(hintPath, "services[].ServiceName.agenticLexeme", StringComparison.OrdinalIgnoreCase))
            return AgenticAiMcpGoldenManifestSurface.HasServiceNameWithAgenticLexeme(manifest);

        if (string.Equals(hintPath, "relationships[].relationshipType", StringComparison.OrdinalIgnoreCase)
            || string.Equals(hintPath, "relationships[].RelationshipType", StringComparison.OrdinalIgnoreCase))
        {
            return AgenticAiMcpGoldenManifestSurface.HasToolLikeRelationship(manifest);
        }

        if (string.Equals(hintPath, "relationships[].Description", StringComparison.OrdinalIgnoreCase))
            return AgenticAiMcpGoldenManifestSurface.HasToolLikeRelationship(manifest);

        if (string.Equals(hintPath, "metadata.DecisionTraceIds", StringComparison.OrdinalIgnoreCase))
            return manifest.Metadata.DecisionTraceIds is { Count: > 0 };

        if (string.Equals(hintPath, "metadata.ChangeDescription", StringComparison.OrdinalIgnoreCase))
            return AgenticAiMcpGoldenManifestSurface.HasNonEmptyChangeDescription(manifest);

        return false;
    }

    private static bool HasAnyServiceName(GoldenManifest manifest)
    {
        foreach (ManifestService service in manifest.Services)
        {
            if (!string.IsNullOrWhiteSpace(service.ServiceName))
                return true;
        }

        return false;
    }
}