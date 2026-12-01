using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

using ArchLucid.Application.Runs.Orchestration.Pipeline;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Analysis;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Scoping;
using ArchLucid.Decisioning.Findings;
using ArchLucid.Persistence.Audit;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Orchestration.AnalysisRecovery;
using ArchLucid.Core.Persistence.Serialization;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ArchLucid.Application.Findings;

/// <summary>Adjudicates evidence on an unsealed, durable Authority findings checkpoint without editing the checkpoint.</summary>
public sealed class PreSealFindingConflictReviewService(
    IRunRepository runs,
    IAuditRepository audit,
    IAuditService auditWriter,
    IOptionsMonitor<AnalysisStageExecutionOptions> options,
    TimeProvider clock,
    ILogger<PreSealFindingConflictReviewService> logger,
    IAnalysisRecoveryRepository? checkpoints = null,
    IAuthorityFindingsReviewDraftRepository? drafts = null)
{
    private const string EventType = AuditEventTypes.PreSealFindingConflictAccepted;
    internal const string AwaitingReviewCode = "authority_preseal_review_pending";
    private const string ConflictReason = "The run is paused for pre-seal finding conflict review.";

    public sealed record Review(string ConflictId, string EvidenceRevision, FindingMergeReviewEvidence Evidence, bool Accepted)
    {
        // A read-only aid for the operator. Never serialized into private draft evidence or its receipt revision.
        public IReadOnlyList<ConflictDifference> Differences => DescribeDifferences(Evidence);
    }

    [JsonConverter(typeof(JsonStringEnumConverter<ConflictDifference>))]
    public enum ConflictDifference
    {
        Severity,
        Remediation,
        FindingType,
        Category,
        Title,
        Rationale,
        OtherLegacyPayload,
        EvidenceReferences,
        EvidencePackage,
        RelatedNodes,
    }

    internal sealed record Approval(Finding Marker, FindingEngineFailure Failure, FindingMergeReviewEvidence Evidence, string Revision);

    public async Task<IReadOnlyList<Review>?> ListAsync(ScopeContext scope, Guid runId, CancellationToken ct)
    {
        var saved = await LoadAsync(scope, runId, ct);
        if (saved is null)
            return null;

        List<Review> result = [];
        foreach (Approval candidate in Candidates(saved.Value.Scope, saved.Value.Snapshot))
        {
            bool accepted = await HasApprovalAsync(saved.Value.Scope, candidate, ct);
            result.Add(new(candidate.Marker.FindingId, candidate.Revision, candidate.Evidence, accepted));
        }

        return result;
    }

    public async Task<bool> AcceptPrimaryAsync(
        ScopeContext scope, Guid runId, string conflictId, string revision, string rationale, string actorId, CancellationToken ct)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(conflictId);
        ArgumentException.ThrowIfNullOrWhiteSpace(revision);
        ArgumentException.ThrowIfNullOrWhiteSpace(rationale);
        ArgumentException.ThrowIfNullOrWhiteSpace(actorId);
        if (rationale.Length > 1000)
            throw new ArgumentOutOfRangeException(nameof(rationale));

        var saved = await LoadAsync(scope, runId, ct);
        if (saved is null)
            return false;

        Approval? candidate = Candidates(saved.Value.Scope, saved.Value.Snapshot)
            .SingleOrDefault(item => string.Equals(item.Marker.FindingId, conflictId, StringComparison.Ordinal));

        if (candidate is null || !string.Equals(candidate.Revision, revision, StringComparison.Ordinal))
            throw new ConflictException("This conflict does not have matching current source evidence. Reload the review.");

        if (await HasApprovalAsync(saved.Value.Scope, candidate, ct))
            return true;

        var entry = new AuditEvent
        {
            EventId = new Guid(Convert.FromHexString(candidate.Revision.AsSpan(0, 32))),
            EventType = EventType,
            ActorUserId = actorId,
            ActorUserName = actorId,
            ExplicitActor = true,
            CorrelationId = candidate.Revision,
            RunId = runId,
            TenantId = saved.Value.Scope.TenantId,
            WorkspaceId = saved.Value.Scope.WorkspaceId,
            ProjectId = saved.Value.Scope.ProjectId,
            OccurredUtc = clock.GetUtcNow().UtcDateTime,
            DataJson = JsonSerializer.Serialize(new
            {
                saved.Value.Snapshot.FindingsSnapshotId,
                conflictId,
                candidate.Revision,
                candidate.Evidence.PrimaryFindingId,
                rationale = rationale.Trim(),
            }),
        };

        try
        {
            // A racing, identical acceptance has the same event id. It can never create a second decision.
            await DurableAuditLogRetry.LogOrThrowAsync(token => auditWriter.LogAsync(entry, token), logger,
                "pre-seal finding conflict acceptance", ct, maxAttempts: 1, auditEventTypeForMetrics: EventType);
        }
        catch (DurableAuditWriteFailedException)
        {
            if (!await HasApprovalAsync(saved.Value.Scope, candidate, ct))
                throw;
        }

        if (!await HasApprovalAsync(saved.Value.Scope, candidate, ct))
            throw new ConflictException("The pre-seal acceptance could not be verified in the durable audit store.");

        return true;
    }

    internal async Task<bool> HasPendingReviewCheckpointAsync(ScopeContext scope, RunRecord run, CancellationToken ct)
    {
        if (!options.CurrentValue.EnableDurableAuthorityRecovery ||
            !options.CurrentValue.EnablePreSealFindingConflictReview ||
            checkpoints is null || run.CompletedUtc is not null ||
            string.Equals(run.LegacyRunStatus, nameof(ArchitectureRunStatus.Failed), StringComparison.OrdinalIgnoreCase) ||
            scope.TenantId == Guid.Empty || scope.WorkspaceId == Guid.Empty || scope.ProjectId == Guid.Empty)
            return false;

        ProjectScopeKey key = ProjectScopeKey.From(scope);
        if (!IsOpenDraftRun(key, run, run.RunId))
            return false;

        // A status label needs only the scoped checkpoint pointer, never the private draft.
        var saved = await checkpoints.ReadAsync(
            new AnalysisRecoveryStageKey(key, "authority", run.RunId, AuthorityPipelineStageNames.Findings), ct);
        return saved is { State: "succeeded" } && TryParseDraftReference(saved.ResultReference, out _);
    }

    internal static ConflictException AwaitingReview() => new(ConflictReason, AwaitingReviewCode);

    internal async Task<bool> CanResumeAsync(ScopeContext scope, Guid runId, CancellationToken ct)
    {
        var saved = await LoadAsync(scope, runId, ct);
        if (saved is null || !HasConflict(saved.Value.Snapshot))
            return false;

        await RequireApprovalsAsync(saved.Value.Scope, saved.Value.Snapshot, ct);
        return true;
    }

    internal async Task<IReadOnlyList<Approval>> RequireApprovalsAsync(
        ProjectScopeKey scope, FindingsSnapshot snapshot, CancellationToken ct)
    {
        if (!HasConflict(snapshot))
            return [];

        IReadOnlyList<Approval> candidates = Candidates(scope, snapshot);
        HashSet<FindingEngineFailure> matched = [];
        foreach (Approval candidate in candidates)
        {
            if (!matched.Add(candidate.Failure) || !await HasApprovalAsync(scope, candidate, ct))
                throw AwaitingReview();
        }

        if (snapshot.EngineFailures.Any(failure => IsMergeFailure(failure) && !matched.Contains(failure)))
            throw AwaitingReview();

        return candidates;
    }

    internal static FindingsSnapshot ForPublication(FindingsSnapshot original, IReadOnlyList<Approval> approved)
    {
        // Draft state is never made authoritative in place or read by sealed-run consumers.
        var json = GraphJsonSerialization.EntityJsonOptions;
        FindingsSnapshot revised = JsonSerializer.Deserialize<FindingsSnapshot>(
            JsonSerializer.SerializeToUtf8Bytes(original, json), json)
            ?? throw new InvalidOperationException("The reviewed findings draft could not be copied.");

        foreach (Finding row in revised.Findings)
            row.Properties.Remove(FindingMergeReviewEvidence.PropertyKey);

        HashSet<FindingEngineFailure> selected = approved.Select(item => item.Failure).ToHashSet();
        revised.EngineFailures = revised.EngineFailures.Where((_, index) => !selected.Contains(original.EngineFailures[index])).ToList();

        foreach (Approval decision in approved)
        {
            Finding marker = revised.Findings.Single(row => row.FindingId == decision.Marker.FindingId);
            marker.FindingType = FindingMergeReviewEvidence.ResolvedType;
            marker.HumanReviewStatus = FindingHumanReviewStatus.NotRequired;
            marker.Properties[FindingMergeReviewEvidence.ResolutionReceiptPropertyKey] = decision.Revision;
            marker.Properties[AuthorityAnalysisCoverage.MergeConflictResolutionActionProperty] =
                nameof(FindingMergeConflictResolutionAction.AcceptPrimary);
        }

        if (revised.EngineFailures.Count == 0 && revised.GenerationStatus == FindingsSnapshotGenerationStatus.PartiallyComplete)
            revised.GenerationStatus = FindingsSnapshotGenerationStatus.Complete;

        revised.FindingsSnapshotId = Guid.NewGuid();
        return revised;
    }

    internal static string DraftReference(Guid draftId) => $"review:{draftId:D}";

    internal static bool TryParseDraftReference(string? reference, out Guid draftId)
    {
        draftId = default;
        return reference is not null && reference.StartsWith("review:", StringComparison.Ordinal) &&
            Guid.TryParseExact(reference.AsSpan(7), "D", out draftId) && draftId != Guid.Empty;
    }

    private async Task<(ProjectScopeKey Scope, FindingsSnapshot Snapshot)?> LoadAsync(ScopeContext scope, Guid runId, CancellationToken ct)
    {
        if (!options.CurrentValue.EnableDurableAuthorityRecovery || !options.CurrentValue.EnablePreSealFindingConflictReview ||
            checkpoints is null || drafts is null ||
            scope.TenantId == Guid.Empty || scope.WorkspaceId == Guid.Empty || scope.ProjectId == Guid.Empty)
            return null;

        ProjectScopeKey key = ProjectScopeKey.From(scope);
        RunRecord? run = await runs.GetByIdAsync(scope, runId, ct);
        if (run is null || !IsOpenDraftRun(key, run, runId))
            return null;

        var checkpoint = await checkpoints.ReadAsync(
            new AnalysisRecoveryStageKey(key, "authority", runId, AuthorityPipelineStageNames.Findings), ct);

        if (checkpoint is not { State: "succeeded" } || !TryParseDraftReference(checkpoint.ResultReference, out Guid draftId))
            return null;

        FindingsSnapshot? snapshot = await ReadDraftAsync(drafts, key, run, draftId, ct);
        return snapshot is null ? null : (key, snapshot);
    }

    internal static async Task<FindingsSnapshot?> ReadDraftAsync(
        IAuthorityFindingsReviewDraftRepository repository, ProjectScopeKey key, RunRecord run, Guid draftId, CancellationToken ct)
    {
        if (!IsOpenDraftRun(key, run, run.RunId))
            return null;

        FindingsSnapshot? snapshot = await repository.ReadAsync(key, run.RunId, draftId, ct);
        if (snapshot is null || snapshot.RunId != run.RunId || snapshot.FindingsSnapshotId != draftId ||
            snapshot.ContextSnapshotId != run.ContextSnapshotId || snapshot.GraphSnapshotId != run.GraphSnapshotId ||
            !HasConflict(snapshot))
            return null;

        return snapshot;
    }

    private static bool IsOpenDraftRun(ProjectScopeKey key, RunRecord run, Guid runId) =>
        run.RunId == runId && key.Matches(run.TenantId, run.WorkspaceId, run.ScopeProjectId) &&
        run.ArchivedUtc is null && run.FindingsSnapshotId is null && run.GoldenManifestId is null &&
        run.DecisionTraceId is null && run.ArtifactBundleId is null &&
        !string.Equals(run.LegacyRunStatus, nameof(ArchitectureRunStatus.Committed), StringComparison.OrdinalIgnoreCase);

    private async Task<bool> HasApprovalAsync(ProjectScopeKey scope, Approval candidate, CancellationToken ct) =>
        await audit.HasCommittedEventAsync(scope, EventType, candidate.Revision, ct) == true;

    internal static bool HasConflict(FindingsSnapshot snapshot) => snapshot.EngineFailures.Any(IsMergeFailure);

    private static bool IsMergeFailure(FindingEngineFailure failure) =>
        failure.EngineType == FindingMergeReviewEvidence.ConflictEngine &&
        failure.ExceptionType == FindingMergeReviewEvidence.ConflictType;

    private static IReadOnlyList<Approval> Candidates(ProjectScopeKey scope, FindingsSnapshot snapshot)
    {
        List<Approval> candidates = [];
        if (snapshot.CoverageOutputUnavailable || !snapshot.HasRecordedGenerationStatus ||
            snapshot.GenerationStatus is not (FindingsSnapshotGenerationStatus.PartiallyComplete or FindingsSnapshotGenerationStatus.Complete))
            return candidates;

        foreach (Finding marker in snapshot.Findings.Where(row => row.FindingType == FindingMergeReviewEvidence.ConflictType &&
                                                                    row.EngineType == FindingMergeReviewEvidence.ConflictEngine))
        {
            if (!Guid.TryParseExact(marker.FindingId, "N", out _) ||
                !marker.Properties.TryGetValue(FindingMergeReviewEvidence.PropertyKey, out string? json) ||
                FindingMergeReviewEvidence.Read(json) is not { } evidence)
                continue;

            if (snapshot.Findings.Count(row => row.FindingId == marker.FindingId) != 1 ||
                evidence.Candidates.Any(item => item.EvidenceReferences.Count == 0 ||
                    item.EvidenceReferences.Any(string.IsNullOrWhiteSpace)) ||
                !HasWithheldSourceBindings(snapshot, marker.FindingId, evidence))
                continue;

            string failureText = FindingMergeReviewEvidence.DescribeFailure(
                evidence.Candidates.Select(item => item.Engine), evidence.Candidates.Select(item => item.FindingId));

            Finding[] retained = snapshot.Findings.Where(row => row.FindingId == evidence.PrimaryFindingId).ToArray();
            if (retained.Length != 1 || !MatchesPrimary(retained[0], evidence))
                continue;

            FindingEngineFailure[] linked = snapshot.EngineFailures.Where(failure => IsMergeFailure(failure)
                && failure.Category == marker.Category && failure.ErrorMessage == failureText
                && failureText + FindingMergeReviewEvidence.MarkerSuffix == marker.Rationale).ToArray();
            if (linked.Length != 1)
                continue;

            string revision = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new
            {
                Protocol = "authority-preseal-review-v1",
                scope,
                snapshot.RunId,
                snapshot.FindingsSnapshotId,
                marker.FindingId,
                marker.Category,
                linked[0].ErrorMessage,
                Evidence = evidence,
            })));

            candidates.Add(new(marker, linked[0], evidence, revision));
        }

        return candidates;
    }

    private static bool HasWithheldSourceBindings(
        FindingsSnapshot snapshot, string conflictId, FindingMergeReviewEvidence evidence)
    {
        WithheldFindingSummary[] withheld = snapshot.WithheldFindings
            .Where(row => row.ConflictFindingId == conflictId)
            .Take(evidence.Candidates.Count)
            .ToArray();
        return withheld.Length == evidence.Candidates.Count - 1 &&
            evidence.Candidates.Where(source => source.FindingId != evidence.PrimaryFindingId)
                .All(source => withheld.Count(row =>
                    WithheldFindingSummaryMapper.MatchesMergeDroppedSource(row, conflictId, source)) == 1);
    }

    private static bool MatchesPrimary(Finding primary, FindingMergeReviewEvidence evidence)
    {
        FindingMergeReviewCandidate source = evidence.Candidates.Single(item => item.FindingId == evidence.PrimaryFindingId);
        // Enrichment may add evidence links after merge. It must not change or remove what the operator reviewed.
        return source.Engine == primary.EngineType && source.Severity == primary.Severity &&
            source.Title == primary.Title && source.Rationale == primary.Rationale &&
            (source.SourceContext is not { } context ||
                (context.FindingType == primary.FindingType && context.Category == primary.Category &&
                    context.EvidencePackageId == primary.EvidencePackageId)) &&
            source.Recommendations.SequenceEqual(primary.RecommendedActions, StringComparer.Ordinal) &&
            source.EvidenceReferences.All(reference => primary.EvidenceRefs.Contains(reference, StringComparer.Ordinal)) &&
            source.RelatedNodeIds.SequenceEqual(primary.RelatedNodeIds, StringComparer.Ordinal);
    }

    private static IReadOnlyList<ConflictDifference> DescribeDifferences(FindingMergeReviewEvidence evidence)
    {
        FindingMergeReviewCandidate primary = evidence.Candidates.Single(source => source.FindingId == evidence.PrimaryFindingId);
        List<ConflictDifference> differences = [];

        Add(ConflictDifference.Severity, source => source.Severity != primary.Severity);
        Add(ConflictDifference.Remediation, source =>
            !source.Recommendations.SequenceEqual(primary.Recommendations, StringComparer.Ordinal));
        Add(ConflictDifference.FindingType, source => source.SourceContext?.FindingType != primary.SourceContext?.FindingType);
        Add(ConflictDifference.Category, source => source.SourceContext?.Category != primary.SourceContext?.Category);
        Add(ConflictDifference.Title, source => source.Title != primary.Title);
        Add(ConflictDifference.Rationale, source => source.Rationale != primary.Rationale);
        if (differences.Count == 0 && primary.SourceContext is null)
            differences.Add(ConflictDifference.OtherLegacyPayload);

        // Citation order alone is not a provenance difference; remediation order remains significant.
        var references = primary.EvidenceReferences.ToHashSet(StringComparer.Ordinal);
        var nodes = primary.RelatedNodeIds.ToHashSet(StringComparer.Ordinal);
        Add(ConflictDifference.EvidenceReferences, source => !references.SetEquals(source.EvidenceReferences));
        Add(ConflictDifference.EvidencePackage, source =>
            source.SourceContext?.EvidencePackageId != primary.SourceContext?.EvidencePackageId);
        Add(ConflictDifference.RelatedNodes, source => !nodes.SetEquals(source.RelatedNodeIds));
        return differences;

        void Add(ConflictDifference difference, Func<FindingMergeReviewCandidate, bool> differs)
        {
            if (evidence.Candidates.Any(differs))
                differences.Add(difference);
        }
    }
}
