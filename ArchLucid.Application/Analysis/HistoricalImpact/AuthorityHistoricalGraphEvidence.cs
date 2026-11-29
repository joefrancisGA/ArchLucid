using System.Text.Json;

using ArchLucid.Application.Common.Analysis;
using ArchLucid.Application.Runs.Orchestration.Pipeline;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Audit;
using ArchLucid.Persistence.Orchestration.AnalysisRecovery;

using static ArchLucid.Core.Analysis.HistoricalImpact.HistoricalImpactProjection;

namespace ArchLucid.Application.Analysis.HistoricalImpact;

/// <summary>Checks FND-083 AuditEvent pins against the same scoped successful checkpoint and exact parent fences.</summary>
internal static class AuthorityHistoricalGraphEvidence
{
    internal static readonly string NullDigest = AnalysisDependencyFingerprint.Digest<object?>(null);

    internal sealed record Witness(string Pipeline, Guid ExecutionId, string Stage, string GraphVersion,
        string LocalWitness, KeyValuePair<string, string>[]? LocalInputs, string InputVersion,
        KeyValuePair<string, string>[]? Upstream, string OutputWitness, long Fence);

    internal static async Task<Dictionary<string, KeyValuePair<string, string>[]>> ReadAsync(IAuditRepository audit,
        ProjectScopeKey scope, Guid runId, IReadOnlyDictionary<string, AnalysisRecoveryClaim> checkpoints, CancellationToken ct)
    {
        var verified = new Dictionary<string, KeyValuePair<string, string>[]>(StringComparer.Ordinal);

        if (checkpoints.Count == 0)
            return verified;

        var graph = AuthorityDependencyGraph.Definition;
        var events = await audit.GetFilteredAsync(scope.TenantId, scope.WorkspaceId, scope.ProjectId,
            new AuditEventFilter
            {
                RunId = runId, EventType = AuditEventTypes.AnalyticalDependencyCheckpointRecorded,
                ActorUserId = "system.analysis-recovery", Take = 100, IncludeDataJson = true
            }, ct);

        foreach (AuditEvent item in events)
        {
            ct.ThrowIfCancellationRequested();

            if (item.RunId != runId || item.ActorUserId != "system.analysis-recovery" ||
                item.EventType != AuditEventTypes.AnalyticalDependencyCheckpointRecorded ||
                !scope.Matches(item.TenantId, item.WorkspaceId, item.ProjectId) ||
                Parse(item.DataJson) is not { Pipeline: "authority", LocalInputs: { } pins, Upstream: { } parents } row ||
                row.ExecutionId != runId || row.GraphVersion != graph.Version || string.IsNullOrEmpty(row.Stage) ||
                !checkpoints.TryGetValue(row.Stage, out var claim) || claim.Fence != row.Fence ||
                claim.InputVersion != row.InputVersion || row.OutputWitness != AnalysisDependencyFingerprint.Digest(claim.ResultReference) ||
                pins.Any(pin => !IsIdentity(pin.Key) || !IsDigest(pin.Value)) ||
                pins.Select(pin => pin.Key).Distinct(StringComparer.Ordinal).Count() != pins.Length ||
                row.LocalWitness != AnalysisDependencyFingerprint.Digest(pins))
                continue;

            string[] expectedParents = graph.Requirements(row.Stage).ToArray();
            if (!expectedParents.SequenceEqual(parents.Select(parent => parent.Key), StringComparer.Ordinal) ||
                parents.Any(parent => !checkpoints.TryGetValue(parent.Key, out var dependency) ||
                    AnalysisDependencyFingerprint.Digest(new
                    {
                        inputVersion = dependency.InputVersion, resultReference = dependency.ResultReference, fence = dependency.Fence
                    }) != parent.Value) ||
                AnalysisDependencyFingerprint.Create(scope, row.Stage, runId, graph.Version, row.LocalWitness, parents) != row.InputVersion)
                continue;

            verified.TryAdd(row.Stage, pins);
        }

        return verified;
    }

    private static Witness? Parse(string? json)
    {
        if (json is null || json.Length > 8192)
            return null;

        try
        {
            return JsonSerializer.Deserialize<Witness>(json);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
