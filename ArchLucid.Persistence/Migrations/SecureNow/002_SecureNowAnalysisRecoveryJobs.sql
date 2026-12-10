/* Split from 439_AnalysisStageRecovery.sql — SecureNow catalog only (AnalysisStageRecovery stays on architecture catalog). */
IF OBJECT_ID(N'dbo.SecureNowAnalysisRecoveryJobs', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SecureNowAnalysisRecoveryJobs
    (
        TenantId UNIQUEIDENTIFIER NOT NULL,
        WorkspaceId UNIQUEIDENTIFIER NOT NULL,
        ProjectId UNIQUEIDENTIFIER NOT NULL,
        SnapshotId UNIQUEIDENTIFIER NOT NULL,
        SubscriptionId NVARCHAR(128) NULL,
        FullRecompute BIT NOT NULL,
        InputVersion CHAR(64) NOT NULL,
        AdmittedUtc DATETIME2(7) NOT NULL,
        DeadlineUtc DATETIME2(7) NOT NULL,
        Outcome NVARCHAR(16) NULL,
        CONSTRAINT PK_SecureNowAnalysisRecoveryJobs PRIMARY KEY (TenantId, WorkspaceId, ProjectId, SnapshotId),
        CONSTRAINT CK_SecureNowAnalysisRecoveryJobs_Outcome
            CHECK (Outcome IS NULL OR Outcome IN (N'succeeded', N'failed', N'timed_out', N'retry_exhausted'))
    );
    CREATE INDEX IX_SecureNowAnalysisRecoveryJobs_Pending
        ON dbo.SecureNowAnalysisRecoveryJobs (TenantId, AdmittedUtc, SnapshotId) WHERE Outcome IS NULL;
END;
GO