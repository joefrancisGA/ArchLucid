using System.Text.Json;

using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Connections;
using ArchLucid.Persistence.InfraEvidence;

using Dapper;

namespace ArchLucid.Persistence.InfraEvidence;

public sealed class SqlAuditManualEvidenceRepository(ISqlConnectionFactory connectionFactory)
    : IAuditManualEvidenceRepository
{
    public async Task InsertSubmissionAsync(
        AuditManualEvidenceSubmissionRecord submission,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(submission);

        const string sql = """
                           INSERT INTO dbo.AuditManualEvidenceSubmissions
                           (
                               SubmissionId, TenantId, AssessmentId, ControlId, RequirementId,
                               Owner, SubmittedBy, SubmittedUtc, ApplicablePeriodStartUtc, ApplicablePeriodEndUtc,
                               ExpirationUtc, DocumentVersion, DocumentKind, EvidenceHashSha256, BlobPointer,
                               ReviewStatus, ProvenanceKind, ItsmProvider, ItsmExternalKey
                           )
                           VALUES
                           (
                               @SubmissionId, @TenantId, @AssessmentId, @ControlId, @RequirementId,
                               @Owner, @SubmittedBy, @SubmittedUtc, @ApplicablePeriodStartUtc, @ApplicablePeriodEndUtc,
                               @ExpirationUtc, @DocumentVersion, @DocumentKind, @EvidenceHashSha256, @BlobPointer,
                               @ReviewStatus, @ProvenanceKind, @ItsmProvider, @ItsmExternalKey
                           );
                           """;

        using System.Data.IDbConnection conn = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        await conn.ExecuteAsync(
            new CommandDefinition(
                sql,
                new
                {
                    submission.SubmissionId,
                    submission.TenantId,
                    submission.AssessmentId,
                    submission.ControlId,
                    submission.RequirementId,
                    submission.Owner,
                    submission.SubmittedBy,
                    submission.SubmittedUtc,
                    submission.ApplicablePeriodStartUtc,
                    submission.ApplicablePeriodEndUtc,
                    submission.ExpirationUtc,
                    submission.DocumentVersion,
                    submission.DocumentKind,
                    submission.EvidenceHashSha256,
                    submission.BlobPointer,
                    ReviewStatus = (int)submission.ReviewStatus,
                    ProvenanceKind = (int)submission.ProvenanceKind,
                    submission.ItsmProvider,
                    submission.ItsmExternalKey,
                },
                cancellationToken: cancellationToken));
    }

    public async Task InsertSubmissionInScopeAsync(
        ProjectScopeKey scope,
        AuditManualEvidenceSubmissionMutation mutation,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mutation);

        if (mutation.EvidenceHashSha256 is null || mutation.EvidenceHashSha256.Length != 32)
            throw new ArgumentException("Audit evidence SHA-256 must contain exactly 32 bytes.", nameof(mutation));

        const string sql = """
                           INSERT INTO dbo.AuditManualEvidenceSubmissions
                           (
                               SubmissionId, TenantId, AssessmentId, ControlId, RequirementId,
                               Owner, SubmittedBy, SubmittedUtc, ApplicablePeriodStartUtc, ApplicablePeriodEndUtc,
                               ExpirationUtc, DocumentVersion, DocumentKind, EvidenceHashSha256, BlobPointer,
                               ReviewStatus, ProvenanceKind, ItsmProvider, ItsmExternalKey
                           )
                           SELECT
                               @SubmissionId, @TenantId, @AssessmentId, @ControlId, @RequirementId,
                               @Owner, @SubmittedBy, @SubmittedUtc, @ApplicablePeriodStartUtc, @ApplicablePeriodEndUtc,
                               @ExpirationUtc, @DocumentVersion, @DocumentKind, @EvidenceHashSha256, @BlobPointer,
                               @ReviewStatus, @ProvenanceKind, @ItsmProvider, @ItsmExternalKey
                           FROM dbo.AuditAssessments a
                           WHERE a.TenantId = @TenantId AND a.WorkspaceId = @WorkspaceId
                             AND a.ProjectId = @ProjectId AND a.AssessmentId = @AssessmentId
                             AND EXISTS
                             (
                                 SELECT 1
                                 FROM dbo.AuditControls c
                                 WHERE c.TenantId = a.TenantId
                                   AND c.FrameworkId = a.FrameworkId
                                   AND c.ControlId = @ControlId
                             )
                             AND EXISTS
                            (
                                SELECT 1
                                FROM dbo.AuditEvidenceRequirements r
                                WHERE r.TenantId = a.TenantId
                                  AND r.FrameworkId = a.FrameworkId
                                  AND r.ControlId = @ControlId
                                  AND r.RequirementId = @RequirementId
                            );
                           IF @@ROWCOUNT <> 1
                               THROW 50008, 'Audit evidence submission could not be created because the referenced assessment/control/requirement was not found or is not in scope.', 1;
                           """;
        using System.Data.IDbConnection conn = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        await conn.ExecuteAsync(new CommandDefinition(sql, new
        {
            scope.TenantId, scope.WorkspaceId, scope.ProjectId,
            mutation.SubmissionId, mutation.AssessmentId, mutation.ControlId, mutation.RequirementId,
            Owner = mutation.Owner ?? string.Empty, mutation.SubmittedBy, mutation.SubmittedUtc, mutation.ApplicablePeriodStartUtc,
            mutation.ApplicablePeriodEndUtc, mutation.ExpirationUtc, mutation.DocumentVersion, DocumentKind = mutation.DocumentKind ?? string.Empty,
            mutation.EvidenceHashSha256, mutation.BlobPointer, ReviewStatus = (int)mutation.ReviewStatus,
            ProvenanceKind = (int)mutation.ProvenanceKind, mutation.ItsmProvider, mutation.ItsmExternalKey,
        }, cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<AuditManualEvidenceSubmissionRecord>> ListByAssessmentAsync(
        Guid tenantId,
        Guid assessmentId,
        CancellationToken cancellationToken = default)
    {
        const string sql = """
                           SELECT SubmissionId, TenantId, AssessmentId, ControlId, RequirementId,
                                  Owner, SubmittedBy, SubmittedUtc, ApplicablePeriodStartUtc, ApplicablePeriodEndUtc,
                                  ExpirationUtc, DocumentVersion, DocumentKind, EvidenceHashSha256, BlobPointer,
                                  ReviewStatus, ProvenanceKind, ItsmProvider, ItsmExternalKey
                           FROM dbo.AuditManualEvidenceSubmissions
                           WHERE TenantId = @TenantId AND AssessmentId = @AssessmentId
                           ORDER BY SubmittedUtc DESC;
                           """;

        using System.Data.IDbConnection conn = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        IEnumerable<SubmissionRow> rows = await conn.QueryAsync<SubmissionRow>(
            new CommandDefinition(
                sql,
                new { TenantId = tenantId, AssessmentId = assessmentId },
                cancellationToken: cancellationToken));

        return rows.Select(MapSubmission).ToList();
    }

    public async Task<IReadOnlyList<AuditManualEvidenceSubmissionRecord>> ListByAssessmentInScopeAsync(
        ProjectScopeKey scope,
        Guid assessmentId,
        CancellationToken cancellationToken = default)
    {
        const string sql = """
                           SELECT m.SubmissionId, m.TenantId, m.AssessmentId, m.ControlId, m.RequirementId,
                                  m.Owner, m.SubmittedBy, m.SubmittedUtc, m.ApplicablePeriodStartUtc, m.ApplicablePeriodEndUtc,
                                  m.ExpirationUtc, m.DocumentVersion, m.DocumentKind, m.EvidenceHashSha256, m.BlobPointer,
                                  m.ReviewStatus, m.ProvenanceKind, m.ItsmProvider, m.ItsmExternalKey
                           FROM dbo.AuditManualEvidenceSubmissions m
                           INNER JOIN dbo.AuditAssessments a
                               ON a.TenantId = m.TenantId AND a.AssessmentId = m.AssessmentId
                           WHERE m.TenantId = @TenantId
                             AND m.AssessmentId = @AssessmentId
                             AND a.WorkspaceId = @WorkspaceId
                             AND a.ProjectId = @ProjectId
                           ORDER BY m.SubmittedUtc DESC;
                           """;
        using System.Data.IDbConnection conn = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        IEnumerable<SubmissionRow> rows = await conn.QueryAsync<SubmissionRow>(
            new CommandDefinition(sql, new { scope.TenantId, scope.WorkspaceId, scope.ProjectId, AssessmentId = assessmentId }, cancellationToken: cancellationToken));
        return rows.Select(MapSubmission).ToList();
    }

    public async Task<IReadOnlyList<AuditManualEvidenceSubmissionRecord>> ListByControlAsync(
        Guid tenantId,
        Guid assessmentId,
        Guid controlId,
        CancellationToken cancellationToken = default)
    {
        const string sql = """
                           SELECT SubmissionId, TenantId, AssessmentId, ControlId, RequirementId,
                                  Owner, SubmittedBy, SubmittedUtc, ApplicablePeriodStartUtc, ApplicablePeriodEndUtc,
                                  ExpirationUtc, DocumentVersion, DocumentKind, EvidenceHashSha256, BlobPointer,
                                  ReviewStatus, ProvenanceKind, ItsmProvider, ItsmExternalKey
                           FROM dbo.AuditManualEvidenceSubmissions
                           WHERE TenantId = @TenantId AND AssessmentId = @AssessmentId AND ControlId = @ControlId
                           ORDER BY SubmittedUtc DESC;
                           """;

        using System.Data.IDbConnection conn = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        IEnumerable<SubmissionRow> rows = await conn.QueryAsync<SubmissionRow>(
            new CommandDefinition(
                sql,
                new { TenantId = tenantId, AssessmentId = assessmentId, ControlId = controlId },
                cancellationToken: cancellationToken));

        return rows.Select(MapSubmission).ToList();
    }

    public async Task<IReadOnlyList<AuditManualEvidenceSubmissionRecord>> ListByControlInScopeAsync(
        ProjectScopeKey scope,
        Guid assessmentId,
        Guid controlId,
        CancellationToken cancellationToken = default)
    {
        const string sql = """
                           SELECT m.SubmissionId, m.TenantId, m.AssessmentId, m.ControlId, m.RequirementId,
                                  m.Owner, m.SubmittedBy, m.SubmittedUtc, m.ApplicablePeriodStartUtc, m.ApplicablePeriodEndUtc,
                                  m.ExpirationUtc, m.DocumentVersion, m.DocumentKind, m.EvidenceHashSha256, m.BlobPointer,
                                  m.ReviewStatus, m.ProvenanceKind, m.ItsmProvider, m.ItsmExternalKey
                           FROM dbo.AuditManualEvidenceSubmissions m
                           INNER JOIN dbo.AuditAssessments a
                               ON a.TenantId = m.TenantId AND a.AssessmentId = m.AssessmentId
                           WHERE m.TenantId = @TenantId
                             AND m.AssessmentId = @AssessmentId
                             AND m.ControlId = @ControlId
                             AND a.WorkspaceId = @WorkspaceId
                             AND a.ProjectId = @ProjectId
                           ORDER BY m.SubmittedUtc DESC;
                           """;
        using System.Data.IDbConnection conn = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        IEnumerable<SubmissionRow> rows = await conn.QueryAsync<SubmissionRow>(
            new CommandDefinition(sql, new
            {
                scope.TenantId, scope.WorkspaceId, scope.ProjectId,
                AssessmentId = assessmentId, ControlId = controlId,
            }, cancellationToken: cancellationToken));
        return rows.Select(MapSubmission).ToList();
    }

    public async Task<AuditManualEvidenceSubmissionRecord?> TryGetByIdAsync(
        Guid tenantId,
        Guid submissionId,
        CancellationToken cancellationToken = default)
    {
        const string sql = """
                           SELECT SubmissionId, TenantId, AssessmentId, ControlId, RequirementId,
                                  Owner, SubmittedBy, SubmittedUtc, ApplicablePeriodStartUtc, ApplicablePeriodEndUtc,
                                  ExpirationUtc, DocumentVersion, DocumentKind, EvidenceHashSha256, BlobPointer,
                                  ReviewStatus, ProvenanceKind, ItsmProvider, ItsmExternalKey
                           FROM dbo.AuditManualEvidenceSubmissions
                           WHERE TenantId = @TenantId AND SubmissionId = @SubmissionId;
                           """;

        using System.Data.IDbConnection conn = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        SubmissionRow? row = await conn.QuerySingleOrDefaultAsync<SubmissionRow>(
            new CommandDefinition(
                sql,
                new { TenantId = tenantId, SubmissionId = submissionId },
                cancellationToken: cancellationToken));

        return row is null ? null : MapSubmission(row);
    }

    public async Task<AuditManualEvidenceSubmissionRecord?> TryGetByIdInScopeAsync(
        ProjectScopeKey scope,
        Guid submissionId,
        CancellationToken cancellationToken = default)
    {
        const string sql = """
                           SELECT m.SubmissionId, m.TenantId, m.AssessmentId, m.ControlId, m.RequirementId,
                                  m.Owner, m.SubmittedBy, m.SubmittedUtc, m.ApplicablePeriodStartUtc, m.ApplicablePeriodEndUtc,
                                  m.ExpirationUtc, m.DocumentVersion, m.DocumentKind, m.EvidenceHashSha256, m.BlobPointer,
                                  m.ReviewStatus, m.ProvenanceKind, m.ItsmProvider, m.ItsmExternalKey
                           FROM dbo.AuditManualEvidenceSubmissions m
                           INNER JOIN dbo.AuditAssessments a
                               ON a.TenantId = m.TenantId AND a.AssessmentId = m.AssessmentId
                           WHERE m.TenantId = @TenantId
                             AND m.SubmissionId = @SubmissionId
                             AND a.WorkspaceId = @WorkspaceId
                             AND a.ProjectId = @ProjectId;
                           """;
        using System.Data.IDbConnection conn = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        SubmissionRow? row = await conn.QuerySingleOrDefaultAsync<SubmissionRow>(
            new CommandDefinition(sql, new { scope.TenantId, scope.WorkspaceId, scope.ProjectId, SubmissionId = submissionId }, cancellationToken: cancellationToken));
        return row is null ? null : MapSubmission(row);
    }

    public async Task InsertArchitectureLinkAsync(
        AuditArchitectureEvidenceLinkRecord link,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(link);

        const string sql = """
                           INSERT INTO dbo.AuditArchitectureEvidenceLinks
                           (LinkId, TenantId, AssessmentId, ControlId, RequirementId, RunId, GoldenManifestId, LinkedBy, LinkedUtc)
                           VALUES
                           (@LinkId, @TenantId, @AssessmentId, @ControlId, @RequirementId, @RunId, @GoldenManifestId, @LinkedBy, @LinkedUtc);
                           """;

        using System.Data.IDbConnection conn = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        await conn.ExecuteAsync(
            new CommandDefinition(
                sql,
                link,
                cancellationToken: cancellationToken));
    }

    public async Task InsertArchitectureLinkInScopeAsync(
        ProjectScopeKey scope,
        AuditArchitectureEvidenceLinkRecord link,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(link);

        if (link.TenantId != scope.TenantId)
            throw new ArgumentException(
                "Scoped audit architecture link contains foreign tenant authority.",
                nameof(link));

        const string sql = """
                           INSERT INTO dbo.AuditArchitectureEvidenceLinks
                           (LinkId, TenantId, AssessmentId, ControlId, RequirementId, RunId, GoldenManifestId, LinkedBy, LinkedUtc)
                           SELECT @LinkId, @TenantId, @AssessmentId, @ControlId, @RequirementId, @RunId,
                                  @GoldenManifestId, @LinkedBy, @LinkedUtc
                           FROM dbo.AuditAssessments a
                           WHERE a.TenantId = @TenantId AND a.WorkspaceId = @WorkspaceId
                             AND a.ProjectId = @ProjectId AND a.AssessmentId = @AssessmentId
                             AND EXISTS (
                                 SELECT 1
                                 FROM dbo.AuditControls c
                                 WHERE c.TenantId = a.TenantId
                                   AND c.FrameworkId = a.FrameworkId
                                   AND c.ControlId = @ControlId
                             )
                             AND EXISTS (
                                 SELECT 1
                                 FROM dbo.AuditEvidenceRequirements r
                                 WHERE r.TenantId = a.TenantId
                                   AND r.FrameworkId = a.FrameworkId
                                   AND r.ControlId = @ControlId
                                   AND r.RequirementId = @RequirementId
                             );
                           IF @@ROWCOUNT <> 1
                               THROW 50009, 'Scoped audit assessment was not found.', 1;
                           """;
        using System.Data.IDbConnection conn = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        await conn.ExecuteAsync(new CommandDefinition(sql, new
        {
            scope.TenantId, scope.WorkspaceId, scope.ProjectId,
            link.LinkId, link.AssessmentId, link.ControlId, link.RequirementId, link.RunId,
            link.GoldenManifestId, link.LinkedBy, link.LinkedUtc,
        }, cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<AuditArchitectureEvidenceLinkRecord>> ListArchitectureLinksByAssessmentAsync(
        Guid tenantId,
        Guid assessmentId,
        CancellationToken cancellationToken = default)
    {
        const string sql = """
                           SELECT LinkId, TenantId, AssessmentId, ControlId, RequirementId, RunId, GoldenManifestId, LinkedBy, LinkedUtc
                           FROM dbo.AuditArchitectureEvidenceLinks
                           WHERE TenantId = @TenantId AND AssessmentId = @AssessmentId
                           ORDER BY LinkedUtc DESC;
                           """;

        using System.Data.IDbConnection conn = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        IEnumerable<ArchitectureLinkRow> rows = await conn.QueryAsync<ArchitectureLinkRow>(
            new CommandDefinition(
                sql,
                new { TenantId = tenantId, AssessmentId = assessmentId },
                cancellationToken: cancellationToken));

        return rows.Select(MapArchitectureLink).ToList();
    }

    public async Task<IReadOnlyList<AuditArchitectureEvidenceLinkRecord>> ListArchitectureLinksByAssessmentIdsAsync(
        Guid tenantId,
        IReadOnlyList<Guid> assessmentIds,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(assessmentIds);

        if (assessmentIds.Count == 0)
            return [];

        List<Guid> distinctAssessmentIds = assessmentIds
            .Where(id => id != Guid.Empty)
            .Distinct()
            .ToList();

        if (distinctAssessmentIds.Count == 0)
            return [];

        const string sql = """
                           SELECT LinkId, TenantId, AssessmentId, ControlId, RequirementId, RunId, GoldenManifestId, LinkedBy, LinkedUtc
                           FROM dbo.AuditArchitectureEvidenceLinks
                           WHERE TenantId = @TenantId AND AssessmentId IN @AssessmentIds
                           ORDER BY AssessmentId, LinkedUtc DESC;
                           """;

        using System.Data.IDbConnection conn = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        IEnumerable<ArchitectureLinkRow> rows = await conn.QueryAsync<ArchitectureLinkRow>(
            new CommandDefinition(
                sql,
                new { TenantId = tenantId, AssessmentIds = distinctAssessmentIds },
                cancellationToken: cancellationToken));

        return rows.Select(MapArchitectureLink).ToList();
    }

    public async Task<IReadOnlyList<AuditArchitectureEvidenceLinkRecord>> ListArchitectureLinksByAssessmentInScopeAsync(
        ProjectScopeKey scope,
        Guid assessmentId,
        CancellationToken cancellationToken = default)
    {
        const string sql = """
                           SELECT l.LinkId, l.TenantId, l.AssessmentId, l.ControlId, l.RequirementId, l.RunId,
                                  l.GoldenManifestId, l.LinkedBy, l.LinkedUtc
                           FROM dbo.AuditArchitectureEvidenceLinks l
                           INNER JOIN dbo.AuditAssessments a
                               ON a.TenantId = l.TenantId AND a.AssessmentId = l.AssessmentId
                           WHERE l.TenantId = @TenantId
                             AND l.AssessmentId = @AssessmentId
                             AND a.WorkspaceId = @WorkspaceId
                             AND a.ProjectId = @ProjectId
                           ORDER BY l.LinkedUtc DESC;
                           """;
        using System.Data.IDbConnection conn = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        IEnumerable<ArchitectureLinkRow> rows = await conn.QueryAsync<ArchitectureLinkRow>(
            new CommandDefinition(sql, new { scope.TenantId, scope.WorkspaceId, scope.ProjectId, AssessmentId = assessmentId }, cancellationToken: cancellationToken));
        return rows.Select(MapArchitectureLink).ToList();
    }

    public async Task<IReadOnlyList<AuditArchitectureEvidenceLinkRecord>> ListArchitectureLinksByAssessmentIdsInScopeAsync(
        ProjectScopeKey scope,
        IReadOnlyList<Guid> assessmentIds,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(assessmentIds);
        cancellationToken.ThrowIfCancellationRequested();

        List<Guid> distinctAssessmentIds = assessmentIds.Where(id => id != Guid.Empty).Distinct().ToList();

        if (distinctAssessmentIds.Count == 0)
            return [];

        const string sql = """
                           SELECT l.LinkId, l.TenantId, l.AssessmentId, l.ControlId, l.RequirementId, l.RunId,
                                  l.GoldenManifestId, l.LinkedBy, l.LinkedUtc
                           FROM dbo.AuditArchitectureEvidenceLinks l
                           INNER JOIN dbo.AuditAssessments a
                               ON a.TenantId = l.TenantId AND a.AssessmentId = l.AssessmentId
                           WHERE l.TenantId = @TenantId
                             AND a.WorkspaceId = @WorkspaceId
                             AND a.ProjectId = @ProjectId
                             AND l.AssessmentId IN (
                                 SELECT Id FROM OPENJSON(@AssessmentIdsJson) WITH (Id uniqueidentifier '$'))
                           ORDER BY l.AssessmentId, l.LinkedUtc DESC;
                           """;

        using System.Data.IDbConnection conn = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        IEnumerable<ArchitectureLinkRow> rows = await conn.QueryAsync<ArchitectureLinkRow>(
            new CommandDefinition(
                sql,
                new
                {
                    scope.TenantId,
                    scope.WorkspaceId,
                    scope.ProjectId,
                    AssessmentIdsJson = JsonSerializer.Serialize(distinctAssessmentIds),
                },
                cancellationToken: cancellationToken));
        return rows.Select(MapArchitectureLink).ToList();
    }

    public async Task<IReadOnlyList<AuditArchitectureEvidenceLinkRecord>> ListArchitectureLinksByControlAsync(
        Guid tenantId,
        Guid assessmentId,
        Guid controlId,
        CancellationToken cancellationToken = default)
    {
        const string sql = """
                           SELECT LinkId, TenantId, AssessmentId, ControlId, RequirementId, RunId, GoldenManifestId, LinkedBy, LinkedUtc
                           FROM dbo.AuditArchitectureEvidenceLinks
                           WHERE TenantId = @TenantId AND AssessmentId = @AssessmentId AND ControlId = @ControlId
                           ORDER BY LinkedUtc DESC;
                           """;

        using System.Data.IDbConnection conn = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        IEnumerable<ArchitectureLinkRow> rows = await conn.QueryAsync<ArchitectureLinkRow>(
            new CommandDefinition(
                sql,
                new { TenantId = tenantId, AssessmentId = assessmentId, ControlId = controlId },
                cancellationToken: cancellationToken));

        return rows.Select(MapArchitectureLink).ToList();
    }

    public async Task<IReadOnlyList<AuditArchitectureEvidenceLinkRecord>> ListArchitectureLinksByControlInScopeAsync(
        ProjectScopeKey scope,
        Guid assessmentId,
        Guid controlId,
        CancellationToken cancellationToken = default)
    {
        const string sql = """
                           SELECT l.LinkId, l.TenantId, l.AssessmentId, l.ControlId, l.RequirementId, l.RunId,
                                  l.GoldenManifestId, l.LinkedBy, l.LinkedUtc
                           FROM dbo.AuditArchitectureEvidenceLinks l
                           INNER JOIN dbo.AuditAssessments a
                               ON a.TenantId = l.TenantId AND a.AssessmentId = l.AssessmentId
                           WHERE l.TenantId = @TenantId
                             AND l.AssessmentId = @AssessmentId
                             AND l.ControlId = @ControlId
                             AND a.WorkspaceId = @WorkspaceId
                             AND a.ProjectId = @ProjectId
                           ORDER BY l.LinkedUtc DESC;
                           """;
        using System.Data.IDbConnection conn = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        IEnumerable<ArchitectureLinkRow> rows = await conn.QueryAsync<ArchitectureLinkRow>(
            new CommandDefinition(sql, new
            {
                scope.TenantId, scope.WorkspaceId, scope.ProjectId,
                AssessmentId = assessmentId, ControlId = controlId,
            }, cancellationToken: cancellationToken));
        return rows.Select(MapArchitectureLink).ToList();
    }

    internal static AuditManualEvidenceSubmissionRecord MapSubmission(SubmissionRow row) =>
        new()
        {
            SubmissionId = row.SubmissionId,
            TenantId = row.TenantId,
            AssessmentId = row.AssessmentId,
            ControlId = row.ControlId,
            RequirementId = row.RequirementId,
            Owner = row.Owner,
            SubmittedBy = row.SubmittedBy,
            SubmittedUtc = row.SubmittedUtc,
            ApplicablePeriodStartUtc = row.ApplicablePeriodStartUtc,
            ApplicablePeriodEndUtc = row.ApplicablePeriodEndUtc,
            ExpirationUtc = row.ExpirationUtc,
            DocumentVersion = row.DocumentVersion,
            DocumentKind = row.DocumentKind,
            EvidenceHashSha256 = row.EvidenceHashSha256,
            BlobPointer = row.BlobPointer,
            ReviewStatus = SecurityEvidenceSqlEnum.RequireOrdinal<AuditEvidenceReviewStatus>(row.ReviewStatus, nameof(row.ReviewStatus)),
            ProvenanceKind = SecurityEvidenceSqlEnum.RequireOrdinal<ProvenanceKind>(row.ProvenanceKind, nameof(row.ProvenanceKind)),
            ItsmProvider = row.ItsmProvider,
            ItsmExternalKey = row.ItsmExternalKey,
        };

    private static AuditArchitectureEvidenceLinkRecord MapArchitectureLink(ArchitectureLinkRow row) =>
        new()
        {
            LinkId = row.LinkId,
            TenantId = row.TenantId,
            AssessmentId = row.AssessmentId,
            ControlId = row.ControlId,
            RequirementId = row.RequirementId,
            RunId = row.RunId,
            GoldenManifestId = row.GoldenManifestId,
            LinkedBy = row.LinkedBy,
            LinkedUtc = row.LinkedUtc,
        };

    internal sealed class SubmissionRow
    {
        public Guid SubmissionId
        {
            get;
            init;
        }

        public Guid TenantId
        {
            get;
            init;
        }

        public Guid AssessmentId
        {
            get;
            init;
        }

        public Guid ControlId
        {
            get;
            init;
        }

        public Guid RequirementId
        {
            get;
            init;
        }

        public string Owner
        {
            get;
            init;
        } = string.Empty;

        public string SubmittedBy
        {
            get;
            init;
        } = string.Empty;

        public DateTime SubmittedUtc
        {
            get;
            init;
        }

        public DateTime? ApplicablePeriodStartUtc
        {
            get;
            init;
        }

        public DateTime? ApplicablePeriodEndUtc
        {
            get;
            init;
        }

        public DateTime? ExpirationUtc
        {
            get;
            init;
        }

        public string? DocumentVersion
        {
            get;
            init;
        }

        public string DocumentKind
        {
            get;
            init;
        } = string.Empty;

        public byte[] EvidenceHashSha256
        {
            get;
            init;
        } = [];

        public string BlobPointer
        {
            get;
            init;
        } = string.Empty;

        public int? ReviewStatus
        {
            get;
            init;
        }

        public int? ProvenanceKind
        {
            get;
            init;
        }

        public string? ItsmProvider
        {
            get;
            init;
        }

        public string? ItsmExternalKey
        {
            get;
            init;
        }
    }

    private sealed class ArchitectureLinkRow
    {
        public Guid LinkId
        {
            get;
            init;
        }

        public Guid TenantId
        {
            get;
            init;
        }

        public Guid AssessmentId
        {
            get;
            init;
        }

        public Guid ControlId
        {
            get;
            init;
        }

        public Guid RequirementId
        {
            get;
            init;
        }

        public Guid RunId
        {
            get;
            init;
        }

        public Guid GoldenManifestId
        {
            get;
            init;
        }

        public string LinkedBy
        {
            get;
            init;
        } = string.Empty;

        public DateTime LinkedUtc
        {
            get;
            init;
        }
    }
}
