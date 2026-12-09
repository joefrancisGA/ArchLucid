using System.Text.Json;

namespace ArchLucid.Application.Governance.AgenticAiMcp;

public static class AgenticAiMcpCuratedRulesDocumentLoader
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    public static AgenticAiMcpCuratedRulesFileDocument LoadFromRepoRoot(string repoRoot)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(repoRoot);

        string path = Path.Combine(
            repoRoot,
            AgenticAiMcpPackConstants.CuratedRulesRelativePath.Replace('/', Path.DirectorySeparatorChar));

        if (!File.Exists(path))
            throw new FileNotFoundException($"AI-06 curated rules artifact not found at '{path}'.");

        return Deserialize(File.ReadAllText(path));
    }

    public static AgenticAiMcpCuratedRulesFileDocument Deserialize(string json)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(json);

        AgenticAiMcpCuratedRulesFileDocument? document =
            JsonSerializer.Deserialize<AgenticAiMcpCuratedRulesFileDocument>(json, JsonOptions);

        if (document?.Rules is null || document.Rules.Count == 0)
            throw new InvalidOperationException("AI-06 curated rules document did not deserialize or has no rules.");

        return document;
    }
}