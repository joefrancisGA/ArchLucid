using ArchLucid.ArtifactSynthesis.Models;

using ArchLucid.Core.Text;

namespace ArchLucid.ArtifactSynthesis.Packaging;

/// <summary>Shared selection of synthesized Mermaid source from an artifact bundle (run export ZIP, DOCX pipeline).</summary>
public static class MermaidDiagramArtifactExtractor
{
    /// <summary>Returns the first nonblank Mermaid diagram source in <paramref name="artifacts" />, empty for blank candidates only, or null when absent.</summary>
    /// <param name="maxChars">When set, trims source to keep downstream consumers bounded.</param>
    public static string? TryGetDiagramSource(IReadOnlyList<SynthesizedArtifact> artifacts, int? maxChars = null)
    {
        ArgumentNullException.ThrowIfNull(artifacts);

        bool foundMermaidArtifact = false;

        foreach (SynthesizedArtifact a in artifacts)
        {
            bool isMermaidType = string.Equals(a.ArtifactType, ArtifactType.MermaidDiagram, StringComparison.Ordinal);
            bool isMermaidFormat = a.Format.Equals("mermaid", StringComparison.OrdinalIgnoreCase);
            bool isMmdName = a.Name.EndsWith(".mmd", StringComparison.OrdinalIgnoreCase);

            if (!isMermaidType && !isMermaidFormat && !isMmdName)
                continue;

            foundMermaidArtifact = true;

            if (string.IsNullOrWhiteSpace(a.Content))
                continue;

            string s = a.Content;

            if (maxChars is { } mc && s.Length > mc)
                return TruncateAtLineBoundary(s, mc) + "\n\n… (truncated)";

            return s;
        }

        return foundMermaidArtifact ? string.Empty : null;
    }

    private static string TruncateAtLineBoundary(string source, int maxChars)
    {
        if (source.Length <= maxChars)
            return source;

        int lastNewline = source.LastIndexOf('\n', maxChars - 1);

        if (lastNewline >= 0)
            return source[..lastNewline];

        return UnicodeTextBoundary.ScalarPrefix(source, maxChars);
    }
}
