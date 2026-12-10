/*
  ArchLucid.SecureNow.sql — SecureNow product-line catalog (greenfield bootstrap).

  Authorized when product-line-catalog-split-contract.json has
  physicalCatalogSplitAuthorized: true (TB-2401 phase 2, ADR 0113).

  - One consolidated DDL file per SecureNow database (same rule as ArchLucid.sql).
  - No cross-database foreign keys to dbo.Runs or authority tables; use logical keys.
  - Production unified catalogs still use ArchLucid.sql until phase 3 cutover migrations run.

  Bootstrap: SqlSchemaBootstrapper SecureNow path (phase 3 wiring) reads this file from
  ArchLucid.Persistence output Scripts/ArchLucid.SecureNow.sql.
*/

IF OBJECT_ID(N'dbo.SecureNowCollectionRuns', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SecureNowCollectionRuns
    (
        TenantId                  UNIQUEIDENTIFIER NOT NULL,
        WorkspaceId               UNIQUEIDENTIFIER NOT NULL,
        ProjectId                 UNIQUEIDENTIFIER NOT NULL,
        RunId                     UNIQUEIDENTIFIER NOT NULL,
        AgentVersion              NVARCHAR(128)    NOT NULL,
        Schedule                  NVARCHAR(512)    NULL,
        StartedUtc                DATETIME2        NOT NULL,
        FinishedUtc               DATETIME2        NULL,
        Status                    INT              NOT NULL,
        SubscriptionsCoveredJson  NVARCHAR(MAX)    NOT NULL CONSTRAINT DF_SecureNowCollectionRuns_Subscriptions DEFAULT (N'[]'),
        ErrorSummary              NVARCHAR(4000)   NULL,
        ZipPath                   NVARCHAR(2048)   NULL,
        ZipSha256                 VARBINARY(32)    NULL,
        ImportedSnapshotId        UNIQUEIDENTIFIER NULL,
        CONSTRAINT PK_SecureNowCollectionRuns PRIMARY KEY CLUSTERED (TenantId, WorkspaceId, ProjectId, RunId)
    );

    CREATE NONCLUSTERED INDEX IX_SecureNowCollectionRuns_Scope_Started
        ON dbo.SecureNowCollectionRuns (TenantId, WorkspaceId, ProjectId, StartedUtc DESC, RunId DESC);

    CREATE NONCLUSTERED INDEX IX_SecureNowCollectionRuns_Scope_Hash
        ON dbo.SecureNowCollectionRuns (TenantId, WorkspaceId, ProjectId, ZipSha256)
        WHERE ZipSha256 IS NOT NULL;
END;
GO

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