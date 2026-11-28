IF OBJECT_ID(N'dbo.CoverageEngineeringCases', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CoverageEngineeringCases
    (
        TenantId uniqueidentifier NOT NULL,
        WorkspaceId uniqueidentifier NOT NULL,
        ProjectId uniqueidentifier NOT NULL,
        SubjectKey char(64) NOT NULL,
        CaseId uniqueidentifier NOT NULL,
        Product varchar(24) NOT NULL,
        ResourceType varchar(128) NOT NULL,
        Dimension varchar(80) NOT NULL,
        Status varchar(20) NOT NULL,
        Severity int NOT NULL,
        VerifiedRevision int NULL,
        GapRevision int NULL,
        VerifiedAssessmentId uniqueidentifier NULL,
        VerifiedEvidenceArtifactId uniqueidentifier NULL,
        VerifiedObservedUtc datetime2(7) NULL,
        VerifiedDimension varchar(80) NULL,
        ProofDimension varchar(80) NULL,
        LastObservedUtc datetime2(7) NOT NULL,
        OwnerId nvarchar(160) NULL,
        ReviewerId nvarchar(160) NULL,
        ReviewCode varchar(32) NULL,
        FixtureDigest char(64) NULL,
        ProofAssessmentId uniqueidentifier NULL,
        UpdatedUtc datetime2(7) NOT NULL,
        CONSTRAINT PK_CoverageEngineeringCases PRIMARY KEY (TenantId, WorkspaceId, ProjectId, SubjectKey),
        CONSTRAINT UQ_CoverageEngineeringCases_ScopedCase UNIQUE (TenantId, WorkspaceId, ProjectId, CaseId),
        CONSTRAINT CK_CoverageEngineeringCases_Status CHECK (Status IN ('baseline','open','triaged','support_verified')),
        CONSTRAINT CK_CoverageEngineeringCases_Severity CHECK (Severity BETWEEN 0 AND 3)
    );
END;
GO

IF OBJECT_ID(N'dbo.CoverageEngineeringImpacts', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CoverageEngineeringImpacts
    (
        TenantId uniqueidentifier NOT NULL,
        WorkspaceId uniqueidentifier NOT NULL,
        ProjectId uniqueidentifier NOT NULL,
        CaseId uniqueidentifier NOT NULL,
        AssessmentId uniqueidentifier NOT NULL,
        EvidenceArtifactId uniqueidentifier NOT NULL,
        ObservedUtc datetime2(7) NOT NULL,
        RevalidatedByAssessmentId uniqueidentifier NULL,
        CONSTRAINT PK_CoverageEngineeringImpacts PRIMARY KEY (TenantId, WorkspaceId, ProjectId, CaseId, AssessmentId),
        CONSTRAINT FK_CoverageEngineeringImpacts_Case FOREIGN KEY (TenantId, WorkspaceId, ProjectId, CaseId)
            REFERENCES dbo.CoverageEngineeringCases (TenantId, WorkspaceId, ProjectId, CaseId) ON DELETE CASCADE
    );
END;
GO

IF OBJECT_ID(N'dbo.CoverageEngineeringReviews', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CoverageEngineeringReviews
    (
        TenantId uniqueidentifier NOT NULL,
        WorkspaceId uniqueidentifier NOT NULL,
        ProjectId uniqueidentifier NOT NULL,
        CaseId uniqueidentifier NOT NULL,
        ReviewId uniqueidentifier NOT NULL,
        OwnerId nvarchar(160) NULL,
        ReviewerId nvarchar(160) NOT NULL,
        ReviewCode varchar(32) NOT NULL,
        Rationale nvarchar(1000) NOT NULL,
        FixtureDigest char(64) NULL,
        ProofAssessmentId uniqueidentifier NULL,
        RecordedUtc datetime2(7) NOT NULL,
        CONSTRAINT PK_CoverageEngineeringReviews PRIMARY KEY (TenantId, WorkspaceId, ProjectId, CaseId, ReviewId),
        CONSTRAINT FK_CoverageEngineeringReviews_Case FOREIGN KEY (TenantId, WorkspaceId, ProjectId, CaseId)
            REFERENCES dbo.CoverageEngineeringCases (TenantId, WorkspaceId, ProjectId, CaseId) ON DELETE CASCADE
    );
END;
GO
