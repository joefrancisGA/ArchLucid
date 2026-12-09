using ArchLucid.Contracts.Architecture;

namespace ArchLucid.Application.OperationalDependencies;

/// <summary>Parses multi-pair failure-domain query options (FND-146).</summary>
public static class FailureDomainIndependenceBatchQuery
{
    public const int MaxPairs = 8;

    public static bool TryParseNodePairs(
        string? raw,
        out IReadOnlyList<FailureDomainNodePair> pairs,
        out string? failure)
    {
        pairs = [];
        failure = null;

        if (string.IsNullOrWhiteSpace(raw))
        {
            return true;
        }

        List<FailureDomainNodePair> parsed = [];

        foreach (string segment in raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            string[] tokens = segment.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            if (tokens.Length != 2 || tokens.Any(static token => string.IsNullOrWhiteSpace(token)))
            {
                failure = "Each nodePairs entry must be primary|standby node ids joined by '|'.";
                return false;
            }

            parsed.Add(new FailureDomainNodePair
            {
                PrimaryNodeId = tokens[0].Trim(),
                StandbyNodeId = tokens[1].Trim(),
            });
        }

        if (parsed.Count > MaxPairs)
        {
            failure = $"At most {MaxPairs} node pairs are allowed.";
            return false;
        }

        pairs = parsed;
        return true;
    }
}