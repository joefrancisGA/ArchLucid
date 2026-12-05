/*
  ArchLucid — SQL Server consolidated schema (system / control-plane catalog only)

  DOCUMENTATION
    Full guide: docs/library/SQL_SCRIPTS.md (DbUp vs this file; system-plane migrations).

  EXECUTION
    - After DatabaseMigrator.RunSystem, SqlSchemaBootstrapper may run this file (idempotent greenfield align).
    - Manual / SSMS: run as-is; requires SQL Server 2014+ style inline INDEX on CREATE TABLE.

  SEMANTICS
    - Safe to run multiple times: CREATE TABLE only if missing (IF OBJECT_ID … IS NULL).
    - Brownfield upgrades remain authoritative via DbUp scripts under Migrations/System/.

  CONTENT
    - dbo.Tenants (tenant directory + commercial metadata)
    - dbo.TenantDatabaseBindings
    - dbo.WarmTenantCatalogStandby (warm catalog pool — TB-018)
    - dbo.TenantDatabaseProvisioningJobs dropped — System/004 (unused; provisioning uses bindings + warm standby)

  SET ANSI_NULLS ON;
  SET QUOTED_IDENTIFIER ON;
*/

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.Tenants', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Tenants
    (
        Id               UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_Tenants PRIMARY KEY,
        Name             NVARCHAR(200)    NOT NULL,
        Slug             NVARCHAR(100)    NOT NULL,
        Tier             NVARCHAR(32)     NOT NULL CONSTRAINT DF_Tenants_Tier DEFAULT N'Standard',
        CreatedUtc       DATETIMEOFFSET   NOT NULL CONSTRAINT DF_Tenants_CreatedUtc DEFAULT SYSUTCDATETIME(),
        SuspendedUtc     DATETIMEOFFSET   NULL,
        EntraTenantId    UNIQUEIDENTIFIER NULL,
        DataRegion NVARCHAR(64) NOT NULL CONSTRAINT DF_Tenants_DataRegion DEFAULT N'default',
        OffboardedUtc DATETIMEOFFSET(7) NULL,
        ErasureEligibleUtc DATETIMEOFFSET(7) NULL,
        LegalHoldUntilUtc DATETIMEOFFSET(7) NULL,
        LegalHoldReason NVARCHAR(500) NULL,
        LegalHoldSetByUserId NVARCHAR(256) NULL,
        LegalHoldSetUtc DATETIMEOFFSET(7) NULL,
        TenantErasureRequestedUtc DATETIMEOFFSET(7) NULL,
        TenantErasureApprovedUtc DATETIMEOFFSET(7) NULL,
        TenantErasureApprovedByUserId NVARCHAR(256) NULL,
        TrialStartUtc    DATETIMEOFFSET   NULL,
        TrialExpiresUtc  DATETIMEOFFSET   NULL,
        TrialRunsLimit   INT              NULL,
        TrialRunsUsed    INT              NOT NULL CONSTRAINT DF_Tenants_TrialRunsUsed DEFAULT 0,
        TrialSeatsLimit  INT              NULL,
        TrialSeatsUsed   INT              NOT NULL CONSTRAINT DF_Tenants_TrialSeatsUsed DEFAULT 0,
        TrialStatus      NVARCHAR(32)     NULL,
        TrialSampleRunId UNIQUEIDENTIFIER NULL,
        TrialArchitecturePreseedEnqueuedUtc DATETIMEOFFSET NULL,
        TrialArchitecturePreseedAttemptCount INT NOT NULL CONSTRAINT DF_Tenants_TrialArchitecturePreseedAttemptCount DEFAULT (0),
        TrialArchitecturePreseedFailedUtc DATETIMEOFFSET(7) NULL,
        TrialArchitecturePreseedLastError NVARCHAR(2048) NULL,
        TrialWelcomeRunId UNIQUEIDENTIFIER NULL,
        TrialFirstManifestCommittedUtc DATETIMEOFFSET NULL,
        BaselineReviewCycleHours DECIMAL(9, 2) NULL,
        BaselineReviewCycleSource NVARCHAR(256) NULL,
        BaselineReviewCycleCapturedUtc DATETIMEOFFSET(7) NULL,
        BaselineManualPrepHoursPerReview DECIMAL(9, 2) NULL,
        BaselinePeoplePerReview INT NULL,
        BaselineManualPrepCapturedUtc DATETIMEOFFSET(7) NULL,
        CompanySize                          NVARCHAR(30) NULL,
        ArchitectureTeamSize                 INT NULL,
        IndustryVertical                     NVARCHAR(100) NULL,
        IndustryVerticalOther                NVARCHAR(200) NULL,
        EnterpriseSeatsLimit INT NULL,
        EnterpriseSeatsUsed INT NOT NULL CONSTRAINT DF_Tenants_EnterpriseSeatsUsed113 DEFAULT (0),
        CONSTRAINT UQ_Tenants_Slug UNIQUE (Slug)
    );
END;
GO

IF NOT EXISTS (
    SELECT 1
    FROM sys.check_constraints
    WHERE name = N'CK_Tenants_BaselineReviewCycleHours_Positive'
      AND parent_object_id = OBJECT_ID(N'dbo.Tenants', N'U'))
BEGIN
    ALTER TABLE dbo.Tenants ADD CONSTRAINT CK_Tenants_BaselineReviewCycleHours_Positive
        CHECK (BaselineReviewCycleHours IS NULL OR BaselineReviewCycleHours > 0);
END;
GO

IF NOT EXISTS (
    SELECT 1
    FROM sys.check_constraints
    WHERE name = N'CK_Tenants_BaselineManualPrepHoursPerReview_Positive'
      AND parent_object_id = OBJECT_ID(N'dbo.Tenants', N'U'))
BEGIN
    ALTER TABLE dbo.Tenants ADD CONSTRAINT CK_Tenants_BaselineManualPrepHoursPerReview_Positive
        CHECK (BaselineManualPrepHoursPerReview IS NULL OR BaselineManualPrepHoursPerReview > 0);
END;
GO

IF NOT EXISTS (
    SELECT 1
    FROM sys.check_constraints
    WHERE name = N'CK_Tenants_BaselinePeoplePerReview_Positive'
      AND parent_object_id = OBJECT_ID(N'dbo.Tenants', N'U'))
BEGIN
    ALTER TABLE dbo.Tenants ADD CONSTRAINT CK_Tenants_BaselinePeoplePerReview_Positive
        CHECK (BaselinePeoplePerReview IS NULL OR BaselinePeoplePerReview > 0);
END;
GO

IF NOT EXISTS (
    SELECT 1
    FROM sys.check_constraints
    WHERE name = N'CK_ArchLucid_SystemTenants_ArchitectureTeamSize_Positive'
      AND parent_object_id = OBJECT_ID(N'dbo.Tenants', N'U'))
BEGIN
    ALTER TABLE dbo.Tenants ADD CONSTRAINT CK_ArchLucid_SystemTenants_ArchitectureTeamSize_Positive
        CHECK (ArchitectureTeamSize IS NULL OR ArchitectureTeamSize > 0);
END;
GO

IF OBJECT_ID(N'dbo.TenantDatabaseBindings', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TenantDatabaseBindings
    (
        TenantId                UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_TenantDatabaseBindings PRIMARY KEY,
        SqlLogicalDatabaseName  NVARCHAR(128)    NOT NULL,
        ProvisioningState       TINYINT          NOT NULL CONSTRAINT DF_TenantDatabaseBindings_State DEFAULT (0),
        LastError               NVARCHAR(4000)   NULL,
        CreatedUtc              DATETIMEOFFSET   NOT NULL CONSTRAINT DF_TenantDatabaseBindings_Created DEFAULT (SYSUTCDATETIME()),
        UpdatedUtc              DATETIMEOFFSET   NOT NULL CONSTRAINT DF_TenantDatabaseBindings_Updated DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT FK_TenantDatabaseBindings_Tenants FOREIGN KEY (TenantId) REFERENCES dbo.Tenants (Id)
    );

    CREATE NONCLUSTERED INDEX IX_TenantDatabaseBindings_ProvisioningState
        ON dbo.TenantDatabaseBindings (ProvisioningState)
        INCLUDE (SqlLogicalDatabaseName, UpdatedUtc);
END;
GO

IF OBJECT_ID(N'dbo.WarmTenantCatalogStandby', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.WarmTenantCatalogStandby
    (
        StandbyId               UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_WarmTenantCatalogStandby PRIMARY KEY,
        SqlLogicalDatabaseName  NVARCHAR(128)    NOT NULL,
        SchemaReadyUtc          DATETIMEOFFSET   NOT NULL CONSTRAINT DF_WarmTenantCatalogStandby_SchemaReady DEFAULT (SYSUTCDATETIME()),
        CreatedUtc              DATETIMEOFFSET   NOT NULL CONSTRAINT DF_WarmTenantCatalogStandby_Created DEFAULT (SYSUTCDATETIME()),
        ClaimedUtc              DATETIMEOFFSET   NULL,
        CONSTRAINT UQ_WarmTenantCatalogStandby_DbName UNIQUE (SqlLogicalDatabaseName)
    );

    CREATE NONCLUSTERED INDEX IX_WarmTenantCatalogStandby_Unclaimed
        ON dbo.WarmTenantCatalogStandby (ClaimedUtc, CreatedUtc)
        INCLUDE (SqlLogicalDatabaseName)
        WHERE ClaimedUtc IS NULL;
END;
GO

-- Control-plane aggregate only. Evidence and scoped audit records remain in their existing stores.
IF OBJECT_ID(N'dbo.ProviderQualityState', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ProviderQualityState
    (
        DeploymentKey CHAR(64) NOT NULL,
        StateJson NVARCHAR(MAX) NOT NULL,
        CONSTRAINT PK_ProviderQualityState PRIMARY KEY (DeploymentKey),
        CONSTRAINT CK_ProviderQualityState_Json CHECK (ISJSON(StateJson) = 1)
    );
END;
GO

/*
  008: System-catalog durable audit (dbo.PlatformAuditEvents) for platform operations outside tenant-scoped dbo.AuditEvents.
*/
SET XACT_ABORT ON;
GO

IF OBJECT_ID(N'dbo.PlatformAuditEvents', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PlatformAuditEvents
    (
        EventId UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_PlatformAuditEvents PRIMARY KEY,
        OccurredUtc DATETIME2 NOT NULL CONSTRAINT DF_PlatformAuditEvents_OccurredUtc DEFAULT SYSUTCDATETIME(),
        EventType NVARCHAR(100) NOT NULL,
        ActorUserId NVARCHAR(200) NOT NULL,
        ActorUserName NVARCHAR(200) NOT NULL,
        SubjectTenantId UNIQUEIDENTIFIER NOT NULL,
        DataJson NVARCHAR(MAX) NOT NULL CONSTRAINT DF_PlatformAuditEvents_DataJson DEFAULT (N'{}'),
        CorrelationId NVARCHAR(200) NULL,
        INDEX IX_PlatformAuditEvents_SubjectTenantId_OccurredUtc NONCLUSTERED (SubjectTenantId, OccurredUtc DESC),
        INDEX IX_PlatformAuditEvents_EventType_OccurredUtc NONCLUSTERED (EventType, OccurredUtc DESC)
    );
END;
GO

IF DATABASE_PRINCIPAL_ID(N'ArchLucidApp') IS NOT NULL
   AND OBJECT_ID(N'dbo.PlatformAuditEvents', N'U') IS NOT NULL
   AND NOT EXISTS (
        SELECT 1
        FROM sys.database_permissions AS dp
        INNER JOIN sys.database_principals AS gp ON dp.grantee_principal_id = gp.principal_id
        WHERE dp.class_desc = N'OBJECT_OR_COLUMN'
          AND dp.major_id = OBJECT_ID(N'dbo.PlatformAuditEvents')
          AND dp.permission_name = N'UPDATE'
          AND dp.state_desc = N'DENY'
          AND gp.name = N'ArchLucidApp')
BEGIN
    DENY UPDATE ON dbo.PlatformAuditEvents TO [ArchLucidApp];
END;
GO

IF DATABASE_PRINCIPAL_ID(N'ArchLucidApp') IS NOT NULL
   AND OBJECT_ID(N'dbo.PlatformAuditEvents', N'U') IS NOT NULL
   AND NOT EXISTS (
        SELECT 1
        FROM sys.database_permissions AS dp
        INNER JOIN sys.database_principals AS gp ON dp.grantee_principal_id = gp.principal_id
        WHERE dp.class_desc = N'OBJECT_OR_COLUMN'
          AND dp.major_id = OBJECT_ID(N'dbo.PlatformAuditEvents')
          AND dp.permission_name = N'DELETE'
          AND dp.state_desc = N'DENY'
          AND gp.name = N'ArchLucidApp')
BEGIN
    DENY DELETE ON dbo.PlatformAuditEvents TO [ArchLucidApp];
END;
GO

/* 009_HistoricalProductDefects.sql */
/* FND-108: global product defects and required corrected-image bindings. */
IF OBJECT_ID(N'dbo.HistoricalProductDefects', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.HistoricalProductDefects
    (
        DefectId UNIQUEIDENTIFIER NOT NULL,
        Status NVARCHAR(32) NOT NULL,
        ComponentKind NVARCHAR(32) NOT NULL,
        ComponentId NVARCHAR(128) NOT NULL,
        AffectedVersionsJson NVARCHAR(MAX) NOT NULL,
        AffectedSha256Json NVARCHAR(MAX) NOT NULL,
        Severity NVARCHAR(32) NOT NULL,
        CorrectedVersion NVARCHAR(128) NOT NULL,
        CorrectedSha256 CHAR(64) NOT NULL,
        CreatedBy NVARCHAR(128) NOT NULL,
        CreatedUtc DATETIMEOFFSET(7) NOT NULL,
        ConfirmedBy NVARCHAR(128) NULL,
        ConfirmedUtc DATETIMEOFFSET(7) NULL,
        CONSTRAINT PK_HistoricalProductDefects PRIMARY KEY (DefectId),
        CONSTRAINT CK_HistoricalProductDefects_Status CHECK (Status IN (N'Draft', N'Confirmed')),
        CONSTRAINT CK_HistoricalProductDefects_Json CHECK (ISJSON(AffectedVersionsJson) = 1 AND ISJSON(AffectedSha256Json) = 1),
        CONSTRAINT CK_HistoricalProductDefects_Confirm CHECK (
            (Status = N'Draft' AND ConfirmedBy IS NULL AND ConfirmedUtc IS NULL)
            OR (Status = N'Confirmed' AND ConfirmedBy IS NOT NULL AND ConfirmedUtc IS NOT NULL))
    );
END;
GO

IF OBJECT_ID(N'dbo.HistoricalProductDefectImages', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.HistoricalProductDefectImages
    (
        DefectId UNIQUEIDENTIFIER NOT NULL,
        Product NVARCHAR(32) NOT NULL,
        Mode NVARCHAR(32) NOT NULL,
        ImageId NVARCHAR(71) NOT NULL,
        EngineBuild NVARCHAR(128) NOT NULL,
        RuntimeVersion NVARCHAR(128) NOT NULL,
        DependencyVersion NVARCHAR(128) NOT NULL,
        ConfigurationVersion NVARCHAR(128) NOT NULL,
        OutputSchema NVARCHAR(128) NOT NULL,
        CanonicalizationVersion NVARCHAR(128) NOT NULL,
        CONSTRAINT PK_HistoricalProductDefectImages PRIMARY KEY (DefectId, Product),
        CONSTRAINT FK_HistoricalProductDefectImages_Defect FOREIGN KEY (DefectId)
            REFERENCES dbo.HistoricalProductDefects (DefectId),
        CONSTRAINT CK_HistoricalProductDefectImages_Product CHECK (Product IN (N'ArchLucid', N'SecureNow'))
    );
END;
GO
