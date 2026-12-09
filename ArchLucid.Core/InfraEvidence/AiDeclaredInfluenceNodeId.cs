using System.Text;

namespace ArchLucid.Core.InfraEvidence;

/// <summary>Synthetic graph node for a human-declared untrusted content source (FND-190).</summary>
public static class AiDeclaredInfluenceNodeId
{
    public const string Prefix = "influence://declared-source/";

    public static string Format(string sourceLabel)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceLabel);

        string normalized = sourceLabel.Trim().ToLowerInvariant();

        StringBuilder builder = new(normalized.Length);

        foreach (char character in normalized)
        {
            if (char.IsLetterOrDigit(character) || character is '-' or '_')
            {
                builder.Append(character);

                continue;
            }

            if (char.IsWhiteSpace(character) || character is '.' or '/' or '\\')
            {
                builder.Append('-');

                continue;
            }

            builder.Append('-');
        }

        string slug = builder.ToString().Trim('-');

        if (slug.Length == 0)
        {
            throw new ArgumentException("Source label does not yield a stable node id.", nameof(sourceLabel));
        }

        return Prefix + slug;
    }
}