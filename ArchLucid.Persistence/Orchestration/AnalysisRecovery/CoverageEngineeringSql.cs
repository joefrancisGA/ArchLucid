namespace ArchLucid.Persistence.Orchestration.AnalysisRecovery;

/// <summary>All coverage operations bind tenant, workspace and project. No platform-wide query is provided.</summary>
internal static class CoverageEngineeringSql
{
    private const string Scope = "TenantId = @TenantId AND WorkspaceId = @WorkspaceId AND ProjectId = @ProjectId";

    public const string LockSubject = "SELECT * FROM dbo.CoverageEngineeringCases WITH (UPDLOCK, HOLDLOCK) WHERE " +
        Scope + " AND SubjectKey = @SubjectKey;";

    public const string LockCase = "SELECT * FROM dbo.CoverageEngineeringCases WITH (UPDLOCK, HOLDLOCK) WHERE " +
        Scope + " AND CaseId = @CaseId;";

    public const string ListCases = "SELECT TOP (250) * FROM dbo.CoverageEngineeringCases WHERE " + Scope +
        " AND Status <> 'baseline' ORDER BY Severity DESC, UpdatedUtc DESC, CaseId;";

    public const string ListImpacts = "SELECT TOP (250) AssessmentId, EvidenceArtifactId, ObservedUtc, RevalidatedByAssessmentId " +
        "FROM dbo.CoverageEngineeringImpacts WHERE " + Scope +
        " AND CaseId = @CaseId ORDER BY CASE WHEN RevalidatedByAssessmentId IS NULL THEN 0 ELSE 1 END, ObservedUtc, AssessmentId;";

    public const string FindOpenContradictionCase = """
        SELECT c.CaseId
        FROM dbo.CoverageEngineeringCases AS c
        WHERE c.TenantId = @TenantId AND c.WorkspaceId = @WorkspaceId AND c.ProjectId = @ProjectId
            AND c.SubjectKey = @SubjectKey AND c.Product = @Product AND c.Dimension = @Dimension
            AND c.Status IN ('open', 'triaged')
            AND EXISTS (
                SELECT 1
                FROM dbo.CoverageEngineeringImpacts AS i
                WHERE i.TenantId = c.TenantId AND i.WorkspaceId = c.WorkspaceId AND i.ProjectId = c.ProjectId
                    AND i.CaseId = c.CaseId AND i.AssessmentId = @AssessmentId
                    AND i.EvidenceArtifactId = @EvidenceArtifactId AND i.RevalidatedByAssessmentId IS NULL
            );
        """;

    public const string GetMetrics = "SELECT " +
        "(SELECT COUNT(1) FROM dbo.CoverageEngineeringCases WHERE " + Scope + " AND Status IN ('open','triaged')) AS OpenCases, " +
        "(SELECT COUNT(1) FROM dbo.CoverageEngineeringCases WHERE " + Scope + " AND Status = 'support_verified') AS VerifiedGains, " +
        "(SELECT COUNT(1) FROM dbo.CoverageEngineeringImpacts WHERE " + Scope + " AND RevalidatedByAssessmentId IS NULL) AS PendingImpacts, " +
        "(SELECT COUNT(1) FROM dbo.CoverageEngineeringImpacts WHERE " + Scope + " AND RevalidatedByAssessmentId IS NOT NULL) AS RevalidatedImpacts;";

    public const string ExistingImpact = "SELECT COUNT(1) FROM dbo.CoverageEngineeringImpacts WHERE " + Scope +
        " AND CaseId = @CaseId AND AssessmentId = @AssessmentId;";

    public const string InsertCase = """
        INSERT INTO dbo.CoverageEngineeringCases
            (TenantId, WorkspaceId, ProjectId, SubjectKey, CaseId, Product, ResourceType, Dimension, Status, Severity,
             VerifiedRevision, GapRevision, VerifiedAssessmentId, VerifiedEvidenceArtifactId, VerifiedObservedUtc,
             VerifiedDimension, ProofDimension, LastObservedUtc, UpdatedUtc)
        VALUES (@TenantId, @WorkspaceId, @ProjectId, @SubjectKey, @CaseId, @Product, @ResourceType, @Dimension, @Status, @Severity,
                @VerifiedRevision, @GapRevision, @VerifiedAssessmentId, @VerifiedEvidenceArtifactId, @VerifiedObservedUtc,
                @VerifiedDimension, @ProofDimension, @LastObservedUtc, @UpdatedUtc);
        """;

    public const string UpdateCase = """
        UPDATE dbo.CoverageEngineeringCases SET
            Status = @Status, Severity = @Severity, VerifiedRevision = @VerifiedRevision, GapRevision = @GapRevision,
            VerifiedAssessmentId = @VerifiedAssessmentId, VerifiedEvidenceArtifactId = @VerifiedEvidenceArtifactId,
            VerifiedObservedUtc = @VerifiedObservedUtc, VerifiedDimension = @VerifiedDimension,
            ProofDimension = @ProofDimension, LastObservedUtc = @LastObservedUtc,
            OwnerId = @OwnerId, ReviewerId = @ReviewerId, ReviewCode = @ReviewCode,
            FixtureDigest = @FixtureDigest, ProofAssessmentId = @ProofAssessmentId, UpdatedUtc = @UpdatedUtc
        WHERE
        """ + " " + Scope + " AND CaseId = @CaseId;";

    public const string AddImpact = """
        INSERT INTO dbo.CoverageEngineeringImpacts
            (TenantId, WorkspaceId, ProjectId, CaseId, AssessmentId, EvidenceArtifactId, ObservedUtc)
        VALUES (@TenantId, @WorkspaceId, @ProjectId, @CaseId, @AssessmentId, @EvidenceArtifactId, @ObservedUtc);
        """;

    public const string Revalidate = """
        UPDATE dbo.CoverageEngineeringImpacts SET RevalidatedByAssessmentId = @AssessmentId
        WHERE
        """ + " " + Scope + " AND CaseId = @CaseId AND EvidenceArtifactId = @EvidenceArtifactId " +
        "AND AssessmentId <> @AssessmentId AND ObservedUtc < @ObservedUtc AND RevalidatedByAssessmentId IS NULL;";

    public const string AddReview = """
        INSERT INTO dbo.CoverageEngineeringReviews
            (TenantId, WorkspaceId, ProjectId, CaseId, ReviewId, OwnerId, ReviewerId, ReviewCode,
             Rationale, FixtureDigest, ProofAssessmentId, RecordedUtc)
        VALUES (@TenantId, @WorkspaceId, @ProjectId, @CaseId, @ReviewId, @OwnerId, @ReviewerId, @ReviewCode,
                @Rationale, @FixtureDigest, @ProofAssessmentId, @UpdatedUtc);
        """;
}
