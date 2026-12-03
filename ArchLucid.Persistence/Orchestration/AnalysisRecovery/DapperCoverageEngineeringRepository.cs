using System.Data;
using System.Text.Json;

using ArchLucid.Core.Analysis;
using ArchLucid.Core.Integration;
using ArchLucid.Core.Persistence.ApplicationPorts.AnalysisRecovery;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Connections;
using ArchLucid.Persistence.IntegrationOutbox;
using ArchLucid.Persistence.Serialization;

using Dapper;

namespace ArchLucid.Persistence.Orchestration.AnalysisRecovery;

/// <summary>Serializes each scoped subject and commits its first signal and notification atomically.</summary>
public sealed class DapperCoverageEngineeringRepository(
    ISqlConnectionFactory connections, IIntegrationEventOutboxRepository outbox) : ICoverageEngineeringRepository
{
    public async Task ObserveAsync(ProjectScopeKey scope, CoverageEngineeringSignal signal, CancellationToken ct)
    {
        if (!CoverageEngineeringSignalPolicy.ValidSignalFamily(signal))
            return;

        await using var connection = await connections.CreateOpenConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(ct);
        var key = new { scope.TenantId, scope.WorkspaceId, scope.ProjectId, signal.SubjectKey };
        bool evaluated = signal.Observation == CoverageEngineeringSignalPolicy.Evaluated;
        var item = await connection.QuerySingleOrDefaultAsync<CoverageEngineeringCase>(
            Command(CoverageEngineeringSql.LockSubject, key, transaction, ct));

        if (item is null && (evaluated && signal.Dimension == CoverageEngineeringSignalPolicy.UnmappedDimension ||
            !evaluated && !CoverageEngineeringSignalPolicy.ShouldEscalate(signal.Observation, null)))
            return;

        bool isNew = item is null;
        item ??= new CoverageEngineeringCase
        {
            CaseId = Guid.NewGuid(), SubjectKey = signal.SubjectKey, Product = signal.Product, ResourceType = signal.ResourceType,
            Dimension = signal.Dimension, Status = "baseline",
        };

        if (item.LastObservedUtc > signal.ObservedUtc)
            return;

        bool open = item.Status is "open" or "triaged";
        bool shouldEscalate = CoverageEngineeringSignalPolicy.ShouldEscalate(signal.Observation, item.VerifiedRevision);

        if (shouldEscalate && !isNew && await connection.ExecuteScalarAsync<int>(Command(CoverageEngineeringSql.ExistingImpact,
                new { scope.TenantId, scope.WorkspaceId, scope.ProjectId, item.CaseId, signal.AssessmentId }, transaction, ct)) > 0)
            return;

        bool notify = shouldEscalate && !open;
        item.LastObservedUtc = signal.ObservedUtc;
        item.UpdatedUtc = signal.ObservedUtc;

        if (notify)
        {
            item.Status = "open";
            item.GapRevision = signal.EngineRevision ?? item.VerifiedRevision;
            item.VerifiedAssessmentId = null;
            item.VerifiedEvidenceArtifactId = null;
            item.VerifiedObservedUtc = null;
            item.VerifiedDimension = null;
            item.ProofAssessmentId = null;
            item.ProofDimension = null;
            item.FixtureDigest = null;
            item.ReviewerId = null;
            item.ReviewCode = null;
            item.Severity = 0;
        }

        if (shouldEscalate)
        {
            item.Severity = Math.Max(item.Severity, CoverageEngineeringSignalPolicy.Severity(signal.Dimension, signal.Observation, signal.TriageSeverity));
            item.GapRevision = Math.Max(item.GapRevision ?? 0, signal.EngineRevision ?? item.VerifiedRevision ?? 0);
            item.VerifiedAssessmentId = null;
            item.VerifiedEvidenceArtifactId = null;
            item.VerifiedObservedUtc = null;
            item.VerifiedDimension = null;
        }

        if (evaluated && (item.VerifiedRevision is null || signal.EngineRevision >= item.VerifiedRevision))
        {
            item.VerifiedRevision = signal.EngineRevision;
            item.VerifiedAssessmentId = signal.AssessmentId;
            item.VerifiedEvidenceArtifactId = signal.EvidenceArtifactId;
            item.VerifiedObservedUtc = signal.ObservedUtc;
            item.VerifiedDimension = signal.EvaluatedDimension;
        }

        var parameters = new DynamicParameters(item);
        parameters.AddDynamicParams(key);
        parameters.Add(nameof(signal.AssessmentId), signal.AssessmentId);
        parameters.Add(nameof(signal.EvidenceArtifactId), signal.EvidenceArtifactId);
        parameters.Add(nameof(signal.ObservedUtc), signal.ObservedUtc);
        await connection.ExecuteAsync(Command(isNew ? CoverageEngineeringSql.InsertCase : CoverageEngineeringSql.UpdateCase,
            parameters, transaction, ct));

        if (shouldEscalate)
            await connection.ExecuteAsync(Command(CoverageEngineeringSql.AddImpact, parameters, transaction, ct));

        if (evaluated && item.Status == "support_verified" && signal.EvaluatedDimension == item.ProofDimension
            && signal.EngineRevision > (item.GapRevision ?? 0))
            await connection.ExecuteAsync(Command(CoverageEngineeringSql.Revalidate, parameters, transaction, ct));

        if (notify)
        {
            // Only a case identifier and severity leave the engineering store. The outbox carries exact routing scope.
            byte[] payload = JsonSerializer.SerializeToUtf8Bytes(new { schemaVersion = 1, item.CaseId, item.Severity },
                AuditJsonSerializationOptions.Instance);
            string messageId = $"coverage:{item.CaseId:N}:{signal.AssessmentId:N}";
            await outbox.EnqueueAsync(null, IntegrationEventTypes.CoverageEngineeringEscalatedV1, messageId, payload,
                scope.TenantId, scope.WorkspaceId, scope.ProjectId, connection, transaction, ct);
        }

        await transaction.CommitAsync(ct);
    }

    public async Task<CoverageEngineeringMetrics> GetMetricsAsync(ProjectScopeKey scope, CancellationToken ct)
    {
        await using var connection = await connections.CreateOpenConnectionAsync(ct);
        return await connection.QuerySingleAsync<CoverageEngineeringMetrics>(
            Command(CoverageEngineeringSql.GetMetrics, scope, null, ct));
    }

    public async Task<IReadOnlyList<CoverageEngineeringCase>> ListCasesAsync(ProjectScopeKey scope, CancellationToken ct)
    {
        await using var connection = await connections.CreateOpenConnectionAsync(ct);
        var rows = await connection.QueryAsync<CoverageEngineeringCase>(Command(CoverageEngineeringSql.ListCases, scope, null, ct));
        return rows.AsList();
    }

    public async Task<IReadOnlyList<CoverageEngineeringImpact>> ListImpactsAsync(
        ProjectScopeKey scope, Guid caseId, CancellationToken ct)
    {
        await using var connection = await connections.CreateOpenConnectionAsync(ct);
        var rows = await connection.QueryAsync<CoverageEngineeringImpact>(Command(CoverageEngineeringSql.ListImpacts,
            new { scope.TenantId, scope.WorkspaceId, scope.ProjectId, CaseId = caseId }, null, ct));
        return rows.AsList();
    }

    public async Task<Guid?> FindOpenContradictionCaseIdAsync(ProjectScopeKey scope, string subjectKey, string product,
        Guid assessmentId, Guid evidenceArtifactId, CancellationToken ct)
    {
        if (subjectKey is not { Length: 64 } || !subjectKey.All(Uri.IsHexDigit)
            || product is not ("authority" or "securenow") || assessmentId == Guid.Empty || evidenceArtifactId == Guid.Empty)
            return null;

        await using var connection = await connections.CreateOpenConnectionAsync(ct);
        return await connection.QuerySingleOrDefaultAsync<Guid?>(Command(CoverageEngineeringSql.FindOpenContradictionCase,
            new
            {
                scope.TenantId, scope.WorkspaceId, scope.ProjectId, SubjectKey = subjectKey, Product = product,
                Dimension = CoverageEngineeringSignalPolicy.ContradictionDimension, AssessmentId = assessmentId,
                EvidenceArtifactId = evidenceArtifactId,
            }, null, ct));
    }

    public async Task<bool> ReviewAsync(ProjectScopeKey scope, Guid caseId, string reviewerId, CoverageEngineeringReview review,
        DateTime recordedUtc, CancellationToken ct)
    {
        await using var connection = await connections.CreateOpenConnectionAsync(ct);
        await using var transaction = await connection.BeginTransactionAsync(ct);
        var key = new { scope.TenantId, scope.WorkspaceId, scope.ProjectId, CaseId = caseId };
        var item = await connection.QuerySingleOrDefaultAsync<CoverageEngineeringCase>(
            Command(CoverageEngineeringSql.LockCase, key, transaction, ct));

        if (item is null || !CoverageEngineeringReviewPolicy.CanRecord(item, reviewerId, review))
            return false;

        bool contradictionReview = CoverageEngineeringReviewPolicy.RequiresLinkedAssessment(item, review);

        if (contradictionReview && await connection.ExecuteScalarAsync<int>(Command(CoverageEngineeringSql.ExistingImpact,
                new { scope.TenantId, scope.WorkspaceId, scope.ProjectId, item.CaseId, AssessmentId = review.ProofAssessmentId },
                transaction, ct)) == 0)
            return false;

        item.UpdatedUtc = recordedUtc;
        item.ReviewerId = reviewerId;
        item.ReviewCode = review.Code;
        item.Status = review.Code == "support_verified" ? "support_verified" : "triaged";

        if (review.Code == "assign")
            item.OwnerId = review.OwnerId;

        if (review.Code == "support_verified")
        {
            item.FixtureDigest = review.FixtureDigest;
            item.ProofAssessmentId = review.ProofAssessmentId;
            item.ProofDimension = item.VerifiedDimension;
        }

        var parameters = new DynamicParameters(item);
        parameters.AddDynamicParams(key);
        parameters.Add("ReviewId", Guid.NewGuid());
        parameters.Add("Rationale", review.Rationale);
        await connection.ExecuteAsync(Command(CoverageEngineeringSql.UpdateCase, parameters, transaction, ct));
        parameters.Add(nameof(review.ProofAssessmentId), review.ProofAssessmentId);
        parameters.Add(nameof(review.FixtureDigest), review.FixtureDigest);
        await connection.ExecuteAsync(Command(CoverageEngineeringSql.AddReview, parameters, transaction, ct));

        if (review.Code == "support_verified" && item.VerifiedEvidenceArtifactId is { } evidence &&
            item.VerifiedObservedUtc is { } observed && item.VerifiedAssessmentId is { } proof)
        {
            parameters.Add("AssessmentId", proof);
            parameters.Add("EvidenceArtifactId", evidence);
            parameters.Add("ObservedUtc", observed);
            await connection.ExecuteAsync(Command(CoverageEngineeringSql.Revalidate, parameters, transaction, ct));
        }

        await transaction.CommitAsync(ct);
        return true;
    }

    private static CommandDefinition Command(string sql, object parameters, IDbTransaction? transaction, CancellationToken ct) =>
        new(sql, parameters, transaction: transaction, cancellationToken: ct);
}
