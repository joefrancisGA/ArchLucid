namespace ArchLucid.Core.InfraEvidence;

/// <summary>
///     Human assertion evidence reference for declared untrusted influence on an AI workload (FND-190).
///     Format: <c>ai-influence:v1|sourceLabel={label}</c>
/// </summary>
public static class AiDeclaredInfluenceEvidenceReference
{
    public const string Prefix = "ai-influence:v1";

    public static bool TryParse(string? evidenceReference, out string sourceLabel)
    {
        sourceLabel = string.Empty;

        if (string.IsNullOrWhiteSpace(evidenceReference))
        {
            return false;
        }

        string trimmed = evidenceReference.Trim();

        if (!trimmed.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        int sourceIndex = trimmed.IndexOf("sourceLabel=", StringComparison.OrdinalIgnoreCase);

        if (sourceIndex < 0)
        {
            return false;
        }

        string label = trimmed[(sourceIndex + "sourceLabel=".Length)..].Trim();

        if (label.Length == 0)
        {
            return false;
        }

        sourceLabel = label;

        return true;
    }

    public static string Format(string sourceLabel)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceLabel);

        return $"{Prefix}|sourceLabel={sourceLabel.Trim()}";
    }
}