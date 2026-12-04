using System.Text;
using System.Text.Json;

using ArchLucid.Core.Retrieval;
using ArchLucid.Core.Scoping;
using ArchLucid.Retrieval.Evaluation;

using ArchLucid.Core.Text;

namespace ArchLucid.AgentRuntime;

/// <summary>Builds bounded <see cref="RetrievalGroundingTraceInsert" /> rows from retrieval queries and hits.</summary>
public static class RetrievalGroundingTraceBuilder
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static RetrievalGroundingTraceInsert Build(
        ScopeContext scope,
        Guid runId,
        string agentName,
        RetrievalQuery query,
        IReadOnlyList<RetrievalHit> hits,
        string? agentExecutionTraceId = null)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentException.ThrowIfNullOrWhiteSpace(agentName);
        ArgumentNullException.ThrowIfNull(query);

        IReadOnlyList<RetrievalHit> safeHits = hits ?? [];

        double citationCoverage = safeHits.Count == 0
            ? 0d
            : RetrievalFaithfulnessEvaluator.Evaluate(safeHits, string.Empty).SupportRatio;

        AgentCompletionTokenUsage.TryConsume(out int? tokensIn, out int? tokensOut, out _);

        GraphRagHitCounts graphRagCounts = GraphRagRetrievalTelemetry.CountFromHits(safeHits);
        double? graphRagExpansionLatencyMs = GraphRagExpansionLatencyAmbient.TakeMilliseconds();
        IterativeRetrievalTraceState? iterativeTrace = IterativeRetrievalAmbient.Take();
        bool graphRagObserved =
            graphRagExpansionLatencyMs.HasValue
            || graphRagCounts.NeighborsAdded > 0
            || graphRagCounts.SeedHits > 0;

        return new RetrievalGroundingTraceInsert
        {
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
            RunId = runId,
            AgentName = agentName.Trim(),
            RetrievedChunkIds = safeHits.Select(static h => h.ChunkId).ToList(),
            TokensIn = tokensIn,
            TokensOut = tokensOut,
            CitationCoverage = citationCoverage,
            QueryText = Truncate(query.QueryText, RetrievalGroundingTraceBounds.MaxQueryTextLength),
            TopK = query.TopK,
            CorpusKind = ResolveCorpusKind(safeHits),
            ScoresJson = BuildBoundedScoresJson(safeHits),
            DocumentIdsJson = BuildBoundedDocumentIdsJson(safeHits),
            AgentExecutionTraceId = string.IsNullOrWhiteSpace(agentExecutionTraceId)
                ? null
                : agentExecutionTraceId.Trim(),
            GraphRagNeighborsAdded = graphRagObserved ? graphRagCounts.NeighborsAdded : null,
            GraphRagSeedHits = graphRagObserved ? graphRagCounts.SeedHits : null,
            GraphRagExpansionLatencyMs = graphRagExpansionLatencyMs,
            IterativeRetrievalRounds = iterativeTrace?.IterativeRetrievalRounds,
            IterativeCritiqueDecisionsJson = iterativeTrace?.IterativeCritiqueDecisionsJson,
        };
    }

    private static string? ResolveCorpusKind(IReadOnlyList<RetrievalHit> hits)
    {
        if (hits.Count == 0)
            return null;

        string? first = hits[0].CorpusKind;

        if (string.IsNullOrWhiteSpace(first))
            return null;

        return hits.All(h => string.Equals(h.CorpusKind, first, StringComparison.OrdinalIgnoreCase))
            ? first
            : "Mixed";
    }

    private static string? BuildBoundedScoresJson(IReadOnlyList<RetrievalHit> hits)
    {
        if (hits.Count == 0)
            return null;

        var scores = hits.Select(static h => new { chunkId = h.ChunkId, score = Math.Round(h.Score, 4) });

        return SerializeBounded(scores, RetrievalGroundingTraceBounds.MaxScoresJsonLength);
    }

    private static string? BuildBoundedDocumentIdsJson(IReadOnlyList<RetrievalHit> hits)
    {
        if (hits.Count == 0)
            return null;

        List<string> documentIds = hits
            .Select(static h => h.DocumentId)
            .Where(static id => !string.IsNullOrWhiteSpace(id))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (documentIds.Count == 0)
            return null;

        return SerializeBounded(documentIds, RetrievalGroundingTraceBounds.MaxDocumentIdsJsonLength);
    }

    private static string SerializeBounded<T>(IEnumerable<T> values, int maxLength)
    {
        StringBuilder json = new("[");

        foreach (T value in values)
        {
            string item = JsonSerializer.Serialize(value, JsonOptions);
            bool needsComma = json.Length > 1;
            int separatorLength = needsComma ? 1 : 0;
            if (item.Length > maxLength - json.Length - separatorLength - 1)
                break; // Keep room for the closing bracket and retain only whole rows.

            if (needsComma)
                json.Append(',');
            json.Append(item);
        }

        return json.Append(']').ToString();
    }

    private static string? Truncate(string? text, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;

        string trimmed = text.Trim();

        if (trimmed.Length <= maxLength)
            return trimmed;

        return UnicodeTextBoundary.ScalarPrefix(trimmed, maxLength);
    }
}
