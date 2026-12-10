/*
  ArchLucid.SecureNow.sql

  GENERATED FILE — DO NOT EDIT BY HAND. Regenerate after SecureNow-band forward migrations change:
    python scripts/ci/build_archlucid_securenow_schema_sql.py

  Product-line operator catalog (TB-2401 / FND-197). Cross-catalog foreign keys are stripped;
  correlators (SnapshotId, RunId, TenantId) remain logical keys only.
*/

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

/* --- from SecureNow/002_SecureNowAnalysisRecoveryJobs.sql --- */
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
GO

/* --- from 356_OperationalSecurityFindings.sql --- */
/*
  356: Operational security findings (IE-09).
*/

SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.OperationalSecurityFindings', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.OperationalSecurityFindings
    (
        FindingId                 UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_OperationalSecurityFindings PRIMARY KEY CLUSTERED,
        TenantId                  UNIQUEIDENTIFIER NOT NULL,
        WorkspaceId               UNIQUEIDENTIFIER NOT NULL,
        ProjectId                 UNIQUEIDENTIFIER NOT NULL,
        Provider                  INT               NOT NULL,
        SourceSystem              NVARCHAR(256)     NOT NULL,
        SourceFindingId           NVARCHAR(512)     NOT NULL,
        CloudResourceId           UNIQUEIDENTIFIER NULL,
        ExternalResourceId        NVARCHAR(1024)    NULL,
        ResourceType              NVARCHAR(256)     NULL,
        SubscriptionOrAccountId   NVARCHAR(256)     NULL,
        ControlId                 NVARCHAR(256)     NULL,
        ControlFramework          NVARCHAR(128)     NULL,
        Title                     NVARCHAR(512)     NOT NULL,
        Description               NVARCHAR(4000)    NULL,
        Severity                  NVARCHAR(64)      NULL,
        RiskScore                 DECIMAL(10, 4)    NULL,
        Exploitability            NVARCHAR(128)     NULL,
        Exposure                  NVARCHAR(128)     NULL,
        BusinessCriticality       NVARCHAR(128)     NULL,
        BlastRadius               NVARCHAR(128)     NULL,
        FirstObservedUtc          DATETIME2         NOT NULL,
        LastObservedUtc           DATETIME2         NOT NULL,
        Status                    INT               NOT NULL,
        RawEvidenceReference      NVARCHAR(1024)    NULL,
        AssessmentId              UNIQUEIDENTIFIER NULL,
        InventoryDiffId           UNIQUEIDENTIFIER NULL,
        AuditEvidenceSnapshotId   UNIQUEIDENTIFIER NULL,
        PayloadHashSha256         VARBINARY(32)     NOT NULL,
        CreatedUtc                DATETIME2         NOT NULL,
        UpdatedUtc                DATETIME2         NOT NULL,
        CONSTRAINT UQ_OperationalSecurityFindings_NaturalKey
            UNIQUE (TenantId, Provider, SourceSystem, SourceFindingId)
    );

    CREATE NONCLUSTERED INDEX IX_OperationalSecurityFindings_Tenant_Status
        ON dbo.OperationalSecurityFindings (TenantId, Status, LastObservedUtc DESC);

    CREATE NONCLUSTERED INDEX IX_OperationalSecurityFindings_Tenant_CloudResource
        ON dbo.OperationalSecurityFindings (TenantId, CloudResourceId)
        WHERE CloudResourceId IS NOT NULL;
END;
GO

IF OBJECT_ID(N'dbo.OperationalSecurityFindingMetadata', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.OperationalSecurityFindingMetadata
    (
        MetadataRowId   UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_OperationalSecurityFindingMetadata PRIMARY KEY CLUSTERED,
        FindingId       UNIQUEIDENTIFIER NOT NULL,
        TenantId        UNIQUEIDENTIFIER NOT NULL,
        MetadataKey     NVARCHAR(128)     NOT NULL,
        MetadataValue   NVARCHAR(1024)    NULL,
        CONSTRAINT FK_OperationalSecurityFindingMetadata_Finding
            FOREIGN KEY (FindingId) REFERENCES dbo.OperationalSecurityFindings (FindingId)
    );

    CREATE UNIQUE NONCLUSTERED INDEX UQ_OperationalSecurityFindingMetadata_Key
        ON dbo.OperationalSecurityFindingMetadata (TenantId, FindingId, MetadataKey);
END;
GO

IF OBJECT_ID(N'dbo.OperationalSecurityFindingObservations', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.OperationalSecurityFindingObservations
    (
        ObservationId       UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_OperationalSecurityFindingObservations PRIMARY KEY CLUSTERED,
        FindingId           UNIQUEIDENTIFIER NOT NULL,
        TenantId            UNIQUEIDENTIFIER NOT NULL,
        ObservedUtc         DATETIME2         NOT NULL,
        Status              INT               NOT NULL,
        Severity            NVARCHAR(64)      NULL,
        RiskScore           DECIMAL(10, 4)    NULL,
        Summary             NVARCHAR(4000)    NULL,
        PayloadHashSha256   VARBINARY(32)     NOT NULL,
        SourceSystem        NVARCHAR(256)     NOT NULL,
        CONSTRAINT FK_OperationalSecurityFindingObservations_Finding
            FOREIGN KEY (FindingId) REFERENCES dbo.OperationalSecurityFindings (FindingId)
    );

    CREATE NONCLUSTERED INDEX IX_OperationalSecurityFindingObservations_Finding
        ON dbo.OperationalSecurityFindingObservations (TenantId, FindingId, ObservedUtc DESC);
END;
GO
GO

/* --- from 359_OperationalSecurityExceptions.sql --- */
/*
  359: Operational security exceptions (IE-12).
*/

SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.OperationalSecurityExceptions', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.OperationalSecurityExceptions
    (
        ExceptionId             UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_OperationalSecurityExceptions PRIMARY KEY CLUSTERED,
        TenantId                  UNIQUEIDENTIFIER NOT NULL,
        WorkspaceId               UNIQUEIDENTIFIER NOT NULL,
        ProjectId                 UNIQUEIDENTIFIER NOT NULL,
        FindingId                 UNIQUEIDENTIFIER NULL,
        PatternId                 UNIQUEIDENTIFIER NULL,
        CloudResourceId           UNIQUEIDENTIFIER NULL,
        OwnerActorKeysJson        NVARCHAR(2048)    NOT NULL,
        Rationale                 NVARCHAR(4000)    NOT NULL,
        ResidualRisk              NVARCHAR(2000)    NULL,
        CompensatingControls      NVARCHAR(4000)    NULL,
        EvidenceReference         NVARCHAR(1024)    NULL,
        ExpirationUtc             DATETIME2         NOT NULL,
        Status                    INT               NOT NULL,
        RequestedByActorKey       NVARCHAR(256)     NOT NULL,
        ApprovedByActorKey          NVARCHAR(256)     NOT NULL,
        PayloadHashSha256         VARBINARY(32)     NOT NULL,
        ExpiryProcessedUtc        DATETIME2         NULL,
        CreatedUtc                DATETIME2         NOT NULL,
        UpdatedUtc                DATETIME2         NOT NULL,
        RevokedUtc                DATETIME2         NULL,
        RevokedByActorKey         NVARCHAR(256)     NULL,
        CONSTRAINT FK_OperationalSecurityExceptions_Finding
            FOREIGN KEY (FindingId) REFERENCES dbo.OperationalSecurityFindings (FindingId)
    );

    CREATE NONCLUSTERED INDEX IX_OperationalSecurityExceptions_Tenant_Status_Expiration
        ON dbo.OperationalSecurityExceptions (TenantId, Status, ExpirationUtc);

    CREATE NONCLUSTERED INDEX IX_OperationalSecurityExceptions_Tenant_Finding
        ON dbo.OperationalSecurityExceptions (TenantId, FindingId)
        WHERE FindingId IS NOT NULL;
END;
GO
GO

/* --- from 381_SecurityEvidencePaths.sql --- */
/*
  381: SecureNow architect — security evidence paths and hops (SA-01).
*/

SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.SecurityEvidencePaths', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SecurityEvidencePaths
    (
        PathId                    UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_SecurityEvidencePaths PRIMARY KEY CLUSTERED,
        TenantId                  UNIQUEIDENTIFIER NOT NULL,
        WorkspaceId               UNIQUEIDENTIFIER NOT NULL,
        ProjectId                 UNIQUEIDENTIFIER NOT NULL,
        SnapshotId                UNIQUEIDENTIFIER NOT NULL,
        PathKind                  INT               NOT NULL,
        PathConfidenceBand        INT               NOT NULL,
        CanonicalHopHashSha256    VARBINARY(32)     NOT NULL,
        WeakestHopOrdinal         INT               NOT NULL,
        WeakestHopReason          NVARCHAR(512)     NOT NULL,
        CrownJewelAssertionId     UNIQUEIDENTIFIER NULL,
        CreatedUtc                DATETIME2         NOT NULL,
        UpdatedUtc                DATETIME2         NOT NULL,
        CONSTRAINT FK_SecurityEvidencePaths_Snapshots

    CREATE NONCLUSTERED INDEX IX_SecurityEvidencePaths_Tenant_Snapshot_Kind
        ON dbo.SecurityEvidencePaths (TenantId, SnapshotId, PathKind);

    CREATE NONCLUSTERED INDEX IX_SecurityEvidencePaths_Tenant_Path
        ON dbo.SecurityEvidencePaths (TenantId, PathId);
END;
GO

IF OBJECT_ID(N'dbo.SecurityEvidencePathHops', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SecurityEvidencePathHops
    (
        HopRowId            UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_SecurityEvidencePathHops PRIMARY KEY CLUSTERED,
        PathId              UNIQUEIDENTIFIER NOT NULL,
        TenantId            UNIQUEIDENTIFIER NOT NULL,
        HopOrdinal          INT               NOT NULL,
        FromNodeId          NVARCHAR(512)     NOT NULL,
        ToNodeId            NVARCHAR(512)     NOT NULL,
        EdgeType            NVARCHAR(128)     NOT NULL,
        ProvenanceKind      INT               NOT NULL,
        HopConfidenceBand   INT               NOT NULL,
        InferenceSource     NVARCHAR(128)     NULL,
        EvidenceReference   NVARCHAR(512)     NOT NULL,
        CloudResourceId     UNIQUEIDENTIFIER NULL,
        CONSTRAINT FK_SecurityEvidencePathHops_Paths
            FOREIGN KEY (PathId) REFERENCES dbo.SecurityEvidencePaths (PathId),
        CONSTRAINT UQ_SecurityEvidencePathHops_Path_Ordinal
            UNIQUE (TenantId, PathId, HopOrdinal)
    );

    CREATE NONCLUSTERED INDEX IX_SecurityEvidencePathHops_Tenant_Path
        ON dbo.SecurityEvidencePathHops (TenantId, PathId, HopOrdinal);
END;
GO

/*
  SQL Server compiles each GO batch against the current catalog. Adding PathId and then
  referencing it for FK/index in the same batch fails with error 207 (invalid column name)
  because the column does not exist at compile time — IF COL_LENGTH does not defer binding.
  See migration 366 for the same pattern.
*/

IF OBJECT_ID(N'dbo.OperationalSecurityFindings', N'U') IS NOT NULL
   AND COL_LENGTH(N'dbo.OperationalSecurityFindings', N'PathId') IS NULL
BEGIN
    ALTER TABLE dbo.OperationalSecurityFindings
        ADD PathId UNIQUEIDENTIFIER NULL;
END;
GO

IF OBJECT_ID(N'dbo.OperationalSecurityFindings', N'U') IS NOT NULL
   AND COL_LENGTH(N'dbo.OperationalSecurityFindings', N'PathId') IS NOT NULL
   AND OBJECT_ID(N'dbo.SecurityEvidencePaths', N'U') IS NOT NULL
   AND NOT EXISTS (
       SELECT 1
       FROM sys.foreign_keys
       WHERE name = N'FK_OperationalSecurityFindings_SecurityEvidencePaths'
         AND parent_object_id = OBJECT_ID(N'dbo.OperationalSecurityFindings'))
BEGIN
    ALTER TABLE dbo.OperationalSecurityFindings
        ADD CONSTRAINT FK_OperationalSecurityFindings_SecurityEvidencePaths
            FOREIGN KEY (PathId) REFERENCES dbo.SecurityEvidencePaths (PathId);
END;
GO

IF OBJECT_ID(N'dbo.OperationalSecurityFindings', N'U') IS NOT NULL
   AND COL_LENGTH(N'dbo.OperationalSecurityFindings', N'PathId') IS NOT NULL
   AND NOT EXISTS (
       SELECT 1
       FROM sys.indexes
       WHERE name = N'IX_OperationalSecurityFindings_Tenant_PathId'
         AND object_id = OBJECT_ID(N'dbo.OperationalSecurityFindings'))
BEGIN
    CREATE NONCLUSTERED INDEX IX_OperationalSecurityFindings_Tenant_PathId
        ON dbo.OperationalSecurityFindings (TenantId, PathId)
        WHERE PathId IS NOT NULL;
END;
GO
GO

/* --- from 382_SecurityEvidencePathRanks.sql --- */
/*
  382: SecureNow architect — path ranking breakdown (SA-09).
*/

SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.SecurityEvidencePathRankWeights', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SecurityEvidencePathRankWeights
    (
        TenantId            UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_SecurityEvidencePathRankWeights PRIMARY KEY CLUSTERED,
        WeightsJson         NVARCHAR(MAX)     NOT NULL,
        UpdatedByActorKey   NVARCHAR(256)     NOT NULL,
        UpdatedUtc          DATETIME2         NOT NULL
    );
END;
GO

IF OBJECT_ID(N'dbo.SecurityEvidencePathRanks', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SecurityEvidencePathRanks
    (
        PathId                      UNIQUEIDENTIFIER NOT NULL,
        TenantId                    UNIQUEIDENTIFIER NOT NULL,
        SnapshotId                  UNIQUEIDENTIFIER NOT NULL,
        RuleVersion                 NVARCHAR(64)      NOT NULL,
        TechnicalExposureScore      DECIMAL(4, 2)     NOT NULL,
        PrivilegeDepthScore         DECIMAL(4, 2)     NOT NULL,
        BlastRadiusScore            DECIMAL(4, 2)     NOT NULL,
        BusinessConsequenceScore    DECIMAL(4, 2)     NULL,
        ConfidenceBandScore         DECIMAL(4, 2)     NOT NULL,
        CompositeSortScore          DECIMAL(6, 3)     NOT NULL,
        RankOrder                   INT               NOT NULL,
        ExplanationSummary          NVARCHAR(1024)    NOT NULL,
        BreakdownJson                 NVARCHAR(MAX)     NOT NULL,
        ComputedUtc                 DATETIME2         NOT NULL,
        CONSTRAINT PK_SecurityEvidencePathRanks PRIMARY KEY CLUSTERED (TenantId, PathId),
        CONSTRAINT FK_SecurityEvidencePathRanks_Paths
            FOREIGN KEY (PathId) REFERENCES dbo.SecurityEvidencePaths (PathId)
    );

    CREATE NONCLUSTERED INDEX IX_SecurityEvidencePathRanks_Tenant_Snapshot_Order
        ON dbo.SecurityEvidencePathRanks (TenantId, SnapshotId, RankOrder);

    CREATE NONCLUSTERED INDEX IX_SecurityEvidencePathRanks_Tenant_Snapshot_Composite
        ON dbo.SecurityEvidencePathRanks (TenantId, SnapshotId, CompositeSortScore DESC, RankOrder);
END;
GO
GO

/* --- from 383_SecurityEvidenceCutPoints.sql --- */
/*
  383: SecureNow architect — cut-point analysis (SA-10).
*/

SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.SecurityEvidenceCutPoints', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SecurityEvidenceCutPoints
    (
        CutPointId              UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_SecurityEvidenceCutPoints PRIMARY KEY CLUSTERED,
        TenantId                UNIQUEIDENTIFIER NOT NULL,
        SnapshotId              UNIQUEIDENTIFIER NOT NULL,
        RuleVersion             NVARCHAR(64)      NOT NULL,
        CutKind                 INT               NOT NULL,
        CutKey                  NVARCHAR(768)     NOT NULL,
        FromNodeId              NVARCHAR(512)     NULL,
        ToNodeId                NVARCHAR(512)     NULL,
        EdgeType                NVARCHAR(128)     NULL,
        PathsCollapsedCount     INT               NOT NULL,
        OperationalCostClass    INT               NOT NULL,
        LeverageScore           DECIMAL(8, 3)     NOT NULL,
        CutOrder                INT               NOT NULL,
        EvidenceReferencesJson  NVARCHAR(MAX)     NOT NULL,
        CollapsedPathIdsJson    NVARCHAR(MAX)     NOT NULL,
        SuggestedPatternKey     NVARCHAR(256)     NULL,
        CloudResourceId         UNIQUEIDENTIFIER NULL,
        ResourceType            NVARCHAR(256)     NULL,
        ComputedUtc             DATETIME2         NOT NULL,
        CONSTRAINT UQ_SecurityEvidenceCutPoints_Tenant_Snapshot_Key
            UNIQUE (TenantId, SnapshotId, CutKey)
    );

    CREATE NONCLUSTERED INDEX IX_SecurityEvidenceCutPoints_Tenant_Snapshot_Order
        ON dbo.SecurityEvidenceCutPoints (TenantId, SnapshotId, CutOrder);

    CREATE NONCLUSTERED INDEX IX_SecurityEvidenceCutPoints_Tenant_Snapshot_Leverage
        ON dbo.SecurityEvidenceCutPoints (TenantId, SnapshotId, LeverageScore DESC, CutOrder);
END;
GO
GO

/* --- from 385_SecurityEvidencePathRouting.sql --- */
/*
  385: SecureNow architect — path organizational routing (SA-15).
*/

SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.SecurityEvidencePathRouting', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SecurityEvidencePathRouting
    (
        RoutingRowId      UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_SecurityEvidencePathRouting PRIMARY KEY CLUSTERED,
        TenantId          UNIQUEIDENTIFIER NOT NULL,
        PathId            UNIQUEIDENTIFIER NOT NULL,
        FindingId         UNIQUEIDENTIFIER NULL,
        RoutingRole       INT               NOT NULL,
        PrincipalId       NVARCHAR(256)     NULL,
        DisplayName       NVARCHAR(512)     NULL,
        ProvenanceKind    INT               NOT NULL,
        SourceReference   NVARCHAR(512)     NOT NULL,
        CreatedUtc        DATETIME2         NOT NULL,
        UpdatedUtc        DATETIME2         NOT NULL,
        CONSTRAINT FK_SecurityEvidencePathRouting_Paths
            FOREIGN KEY (PathId) REFERENCES dbo.SecurityEvidencePaths (PathId),
        CONSTRAINT FK_SecurityEvidencePathRouting_Findings
            FOREIGN KEY (FindingId) REFERENCES dbo.OperationalSecurityFindings (FindingId),
        CONSTRAINT UQ_SecurityEvidencePathRouting_Tenant_Path_Role
            UNIQUE (TenantId, PathId, RoutingRole)
    );

    CREATE NONCLUSTERED INDEX IX_SecurityEvidencePathRouting_Tenant_Path
        ON dbo.SecurityEvidencePathRouting (TenantId, PathId, RoutingRole);
END;
GO
GO

/* --- from 386_SecurityEvidencePathExplanations.sql --- */
/*
  386: SecureNow architect — constrained AI path explanations (SA-17).
*/

SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.SecurityEvidencePathExplanations', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SecurityEvidencePathExplanations
    (
        ExplanationId              UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_SecurityEvidencePathExplanations PRIMARY KEY CLUSTERED,
        PathId                     UNIQUEIDENTIFIER NOT NULL,
        TenantId                   UNIQUEIDENTIFIER NOT NULL,
        ExecutiveSummary           NVARCHAR(MAX)     NOT NULL,
        BusinessImpactHypothesesJson NVARCHAR(MAX)   NOT NULL,
        ProposedRemediationJson    NVARCHAR(MAX)     NOT NULL,
        CitedEvidenceRefsJson      NVARCHAR(MAX)     NOT NULL,
        ProvenanceKind             INT               NOT NULL,
        SimulatorLabel             NVARCHAR(128)     NULL,
        CreatedUtc                 DATETIME2         NOT NULL,
        CONSTRAINT FK_SecurityEvidencePathExplanations_Paths
            FOREIGN KEY (PathId) REFERENCES dbo.SecurityEvidencePaths (PathId)
    );

    CREATE NONCLUSTERED INDEX IX_SecurityEvidencePathExplanations_Tenant_Path
        ON dbo.SecurityEvidencePathExplanations (TenantId, PathId, CreatedUtc DESC);
END;
GO
GO

/* --- from 405_SecureNowQuestionDispositions.sql --- */
/*
  405: SecureNow question dispositions (SN-QQ-01).
  A disposition is tenant/subscription/resource/question-key scoped,
  independent of the snapshot that last updated it.
*/

SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.SecureNowQuestionDispositions', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SecureNowQuestionDispositions
    (
        DispositionId        UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_SecureNowQuestionDispositions PRIMARY KEY CLUSTERED,
        TenantId             UNIQUEIDENTIFIER NOT NULL,
        WorkspaceId          UNIQUEIDENTIFIER NOT NULL,
        ProjectId            UNIQUEIDENTIFIER NOT NULL,
        SnapshotId            UNIQUEIDENTIFIER NOT NULL,
        SubscriptionId       NVARCHAR(128)    NOT NULL,
        ResourceId           NVARCHAR(2048)   NOT NULL CONSTRAINT DF_SecureNowQuestionDispositions_ResourceId DEFAULT (N''),
        QuestionKey          NVARCHAR(256)    NOT NULL,
        IdentityHashSha256   VARBINARY(32)    NOT NULL,
        Source               INT              NOT NULL,
        ScopeKind            INT              NOT NULL,
        Status               INT              NOT NULL,
        AnswerCode           NVARCHAR(128)    NULL,
        AnswerText           NVARCHAR(4000)   NULL,
        Reason               NVARCHAR(4000)   NOT NULL,
        ExpirationUtc        DATETIME2        NOT NULL,
        EvidenceFingerprint  NVARCHAR(512)    NOT NULL,
        ActorKey             NVARCHAR(256)    NOT NULL,
        UpdatedUtc           DATETIME2        NOT NULL,
        AuditEntriesJson     NVARCHAR(MAX)    NOT NULL CONSTRAINT DF_SecureNowQuestionDispositions_AuditEntries DEFAULT (N'[]')
    );

    CREATE UNIQUE NONCLUSTERED INDEX UX_SecureNowQuestionDispositions_Identity
        ON dbo.SecureNowQuestionDispositions (TenantId, IdentityHashSha256);

    CREATE NONCLUSTERED INDEX IX_SecureNowQuestionDispositions_Tenant_Subscription
        ON dbo.SecureNowQuestionDispositions (TenantId, SubscriptionId, UpdatedUtc DESC);
END;
GO
GO

/* --- from 409_SecureNowCollectionRuns.sql --- */
/*
  409: SecureNow collection run records and imported package provenance.
*/

SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.SecureNowCollectionRuns', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SecureNowCollectionRuns
    (
        TenantId                  UNIQUEIDENTIFIER NOT NULL,
        WorkspaceId               UNIQUEIDENTIFIER NOT NULL,
        ProjectId                 UNIQUEIDENTIFIER NOT NULL,
        RunId                     UNIQUEIDENTIFIER NOT NULL,
        AgentVersion              NVARCHAR(128)    NOT NULL,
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
GO

/* --- from 417_SecureNowCollectionTriggerClaims.sql --- */
/*
  SecureNow distributed collection trigger idempotency claim foundation.
  The unique scoped key arbitrates concurrent replicas. Claim ownership does not
  itself imply that an external Azure Automation job was scheduled.
  Do NOT enable automated re-claims until external operation reconciliation exists.
*/
SET NOCOUNT ON;
GO
IF OBJECT_ID(N'dbo.SecureNowCollectionTriggerClaims', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SecureNowCollectionTriggerClaims
    (
        TenantId       UNIQUEIDENTIFIER NOT NULL,
        WorkspaceId    UNIQUEIDENTIFIER NOT NULL,
        ProjectId      UNIQUEIDENTIFIER NOT NULL,
        IdempotencyKey NVARCHAR(256) NOT NULL,
        RunId          UNIQUEIDENTIFIER NOT NULL,
        ClaimState     TINYINT NOT NULL,
        CreatedUtc     DATETIME2 NOT NULL CONSTRAINT DF_SecureNowTriggerClaims_Created DEFAULT SYSUTCDATETIME(),
        UpdatedUtc     DATETIME2 NOT NULL CONSTRAINT DF_SecureNowTriggerClaims_Updated DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_SecureNowCollectionTriggerClaims PRIMARY KEY CLUSTERED
            (TenantId, WorkspaceId, ProjectId, IdempotencyKey),
        CONSTRAINT CK_SecureNowCollectionTriggerClaims_State CHECK (ClaimState IN (0, 1, 2))
    );
    CREATE NONCLUSTERED INDEX IX_SecureNowCollectionTriggerClaims_Run
        ON dbo.SecureNowCollectionTriggerClaims (TenantId, WorkspaceId, ProjectId, RunId);
END;
GO
GO

/* --- from 419_SecureNowCapacityLeases.sql --- */
/*
 SecureNow CAP-03: durable capacity lease primitive.
 Leases are independent of external collection idempotency claims.
 Expired leases are never proof that an external Automation start may be retried.
*/
SET NOCOUNT ON;
GO
IF OBJECT_ID(N'dbo.SecureNowCapacityLeases', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SecureNowCapacityLeases
    (
        TenantId UNIQUEIDENTIFIER NOT NULL,
        WorkloadKey NVARCHAR(64) NOT NULL,
        SlotNumber INT NOT NULL,
        OwnerId UNIQUEIDENTIFIER NULL,
        FencingToken BIGINT NOT NULL CONSTRAINT DF_SecureNowCapacityLeases_Fence DEFAULT (0),
        ExpiresUtc DATETIME2 NOT NULL CONSTRAINT DF_SecureNowCapacityLeases_Expiry DEFAULT ('19000101'),
        CONSTRAINT PK_SecureNowCapacityLeases PRIMARY KEY CLUSTERED (TenantId, WorkloadKey, SlotNumber),
        CONSTRAINT CK_SecureNowCapacityLeases_Slot CHECK (SlotNumber >= 0),
        CONSTRAINT CK_SecureNowCapacityLeases_Fence CHECK (FencingToken >= 0)
    );
END;
GO
GO

/* --- from 421_SecurityEvidencePathSearchCoverage.sql --- */
/*
  421: SecureNow bounded attack-path search coverage.

  A capped search is not evidence of full path coverage. Persist the limit
  reached by each security engine, scoped to the originating snapshot, so
  report consumers can retain explicit unevaluated-path disclosures.

  Additive/idempotent: no backfill or fabricated evidence rows.
*/
SET NOCOUNT ON;
GO

IF OBJECT_ID(N'dbo.SecurityEvidencePathSearchCoverage', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SecurityEvidencePathSearchCoverage
    (
        SearchCoverageId  UNIQUEIDENTIFIER NOT NULL
            CONSTRAINT PK_SecurityEvidencePathSearchCoverage PRIMARY KEY CLUSTERED,
        TenantId          UNIQUEIDENTIFIER NOT NULL,
        WorkspaceId       UNIQUEIDENTIFIER NOT NULL,
        ProjectId         UNIQUEIDENTIFIER NOT NULL,
        SnapshotId        UNIQUEIDENTIFIER NOT NULL,
        EngineName        NVARCHAR(128)    NOT NULL,
        LimitKind         NVARCHAR(64)     NOT NULL,
        LimitValue        INT              NOT NULL,
        PathsEmitted      INT              NOT NULL,
        CreatedUtc        DATETIME2        NOT NULL,
        CONSTRAINT FK_SecurityEvidencePathSearchCoverage_Snapshots
            FOREIGN KEY (SnapshotId)
        CONSTRAINT CK_SecurityEvidencePathSearchCoverage_PathsEmitted
            CHECK (PathsEmitted >= 0)
    );

    CREATE NONCLUSTERED INDEX IX_SecurityEvidencePathSearchCoverage_Scope_Snapshot_Engine
        ON dbo.SecurityEvidencePathSearchCoverage
            (TenantId, WorkspaceId, ProjectId, SnapshotId, EngineName)
        INCLUDE (LimitKind, LimitValue, PathsEmitted, CreatedUtc);
END;
GO
GO

/* --- from 449_PostureObservationLedger.sql --- */
/* Receipt-bound SecureNow posture observations and append-only baseline bindings. */
IF OBJECT_ID(N'dbo.PostureObservations', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PostureObservations
    (
        TenantId UNIQUEIDENTIFIER NOT NULL,
        WorkspaceId UNIQUEIDENTIFIER NOT NULL,
        ProjectId UNIQUEIDENTIFIER NOT NULL,
        SubscriptionId UNIQUEIDENTIFIER NOT NULL,
        SnapshotId UNIQUEIDENTIFIER NOT NULL,
        ProjectionSha256 BINARY(32) NOT NULL,
        EffectiveUtc DATETIME2(7) NOT NULL,
        PayloadSha256 BINARY(32) NOT NULL,
        ObservationJson NVARCHAR(MAX) NOT NULL,
        CONSTRAINT PK_PostureObservations PRIMARY KEY
            (TenantId, WorkspaceId, ProjectId, SubscriptionId, SnapshotId, ProjectionSha256),
        CONSTRAINT FK_PostureObservations_Snapshot FOREIGN KEY (SnapshotId)
    CREATE INDEX IX_PostureObservations_Window
        ON dbo.PostureObservations (TenantId, WorkspaceId, ProjectId, SubscriptionId, EffectiveUtc DESC);
    CREATE INDEX IX_PostureObservations_Snapshot ON dbo.PostureObservations (SnapshotId);
END;
GO

IF OBJECT_ID(N'dbo.PostureBaselineBindings', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PostureBaselineBindings
    (
        TenantId UNIQUEIDENTIFIER NOT NULL,
        WorkspaceId UNIQUEIDENTIFIER NOT NULL,
        ProjectId UNIQUEIDENTIFIER NOT NULL,
        DesignationId UNIQUEIDENTIFIER NOT NULL,
        SubscriptionId UNIQUEIDENTIFIER NOT NULL,
        SnapshotId UNIQUEIDENTIFIER NOT NULL,
        ProjectionSha256 BINARY(32) NOT NULL,
        AcceptedUtc DATETIME2(7) NOT NULL,
        CONSTRAINT PK_PostureBaselineBindings PRIMARY KEY (TenantId, WorkspaceId, ProjectId, DesignationId),
        CONSTRAINT FK_PostureBaselineBindings_Observation FOREIGN KEY
            (TenantId, WorkspaceId, ProjectId, SubscriptionId, SnapshotId, ProjectionSha256)
            REFERENCES dbo.PostureObservations
                (TenantId, WorkspaceId, ProjectId, SubscriptionId, SnapshotId, ProjectionSha256) ON DELETE CASCADE,
        CONSTRAINT FK_PostureBaselineBindings_Designation FOREIGN KEY
            (TenantId, WorkspaceId, ProjectId, DesignationId)
    CREATE INDEX IX_PostureBaselineBindings_Observation
        ON dbo.PostureBaselineBindings (TenantId, WorkspaceId, ProjectId, SubscriptionId, SnapshotId, ProjectionSha256);
END;
GO
GO

/* --- from 452_RepairPostureBaselineDesignationForeignKey.sql --- */
/* Scoped posture baseline repair. Also prepended to an unjournaled 449 so its legacy table guards are no-ops. */
IF OBJECT_ID(N'dbo.PostureObservations', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PostureObservations
    (
        TenantId UNIQUEIDENTIFIER NOT NULL,
        WorkspaceId UNIQUEIDENTIFIER NOT NULL,
        ProjectId UNIQUEIDENTIFIER NOT NULL,
        SubscriptionId UNIQUEIDENTIFIER NOT NULL,
        SnapshotId UNIQUEIDENTIFIER NOT NULL,
        ProjectionSha256 BINARY(32) NOT NULL,
        EffectiveUtc DATETIME2(7) NOT NULL,
        PayloadSha256 BINARY(32) NOT NULL,
        ObservationJson NVARCHAR(MAX) NOT NULL,
        CONSTRAINT PK_PostureObservations PRIMARY KEY
            (TenantId, WorkspaceId, ProjectId, SubscriptionId, SnapshotId, ProjectionSha256),
        CONSTRAINT FK_PostureObservations_Snapshot FOREIGN KEY (SnapshotId)
    CREATE INDEX IX_PostureObservations_Window
        ON dbo.PostureObservations (TenantId, WorkspaceId, ProjectId, SubscriptionId, EffectiveUtc DESC);
    CREATE INDEX IX_PostureObservations_Snapshot ON dbo.PostureObservations (SnapshotId);
END;
GO

IF OBJECT_ID(N'dbo.PostureBaselineBindings', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PostureBaselineBindings
    (
        TenantId UNIQUEIDENTIFIER NOT NULL,
        WorkspaceId UNIQUEIDENTIFIER NOT NULL,
        ProjectId UNIQUEIDENTIFIER NOT NULL,
        DesignationId UNIQUEIDENTIFIER NOT NULL,
        SubscriptionId UNIQUEIDENTIFIER NOT NULL,
        SnapshotId UNIQUEIDENTIFIER NOT NULL,
        ProjectionSha256 BINARY(32) NOT NULL,
        AcceptedUtc DATETIME2(7) NOT NULL,
        CONSTRAINT PK_PostureBaselineBindings PRIMARY KEY (TenantId, WorkspaceId, ProjectId, DesignationId),
        CONSTRAINT FK_PostureBaselineBindings_Observation FOREIGN KEY
            (TenantId, WorkspaceId, ProjectId, SubscriptionId, SnapshotId, ProjectionSha256)
            REFERENCES dbo.PostureObservations
                (TenantId, WorkspaceId, ProjectId, SubscriptionId, SnapshotId, ProjectionSha256) ON DELETE CASCADE
    );
    CREATE INDEX IX_PostureBaselineBindings_Observation
        ON dbo.PostureBaselineBindings (TenantId, WorkspaceId, ProjectId, SubscriptionId, SnapshotId, ProjectionSha256);
END;
GO

-- The child calls the baseline identity DesignationId; the canonical parent key calls it BaselineId.
-- NOTE: Creating a new unique index can be blocking/long-running on large tables when built offline.
-- Prefer an online index build when supported (Azure SQL / SQL Server Enterprise/Developer).
IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.AzureInventoryBaselines') AND name = N'UX_AzureInventoryBaselines_PostureScope'
)
BEGIN
    -- Same-level TRY/CATCH does not catch Express error 1712 during statement compilation.
    -- Keep ONLINE syntax in a child batch so unsupported editions never compile it.
    -- EngineEdition reference: https://learn.microsoft.com/sql/t-sql/functions/serverproperty-transact-sql
    -- 3 = Enterprise/Developer/Evaluation, 5 = Azure SQL Database, 8 = Azure SQL Managed Instance
    IF CONVERT(int, SERVERPROPERTY(N'EngineEdition')) IN (3, 5, 8)
        EXEC sys.sp_executesql N'CREATE UNIQUE INDEX UX_AzureInventoryBaselines_PostureScope
            ON dbo.AzureInventoryBaselines (TenantId, WorkspaceId, ProjectId, BaselineId)
            WITH (ONLINE = ON);';
    ELSE
        CREATE UNIQUE INDEX UX_AzureInventoryBaselines_PostureScope
            ON dbo.AzureInventoryBaselines (TenantId, WorkspaceId, ProjectId, BaselineId);
END;
GO

-- Check existing rows before retiring the legacy FK. Never change or discard a stored binding to make it fit.
IF NOT EXISTS (
    SELECT 1 FROM sys.foreign_keys
    WHERE parent_object_id = OBJECT_ID(N'dbo.PostureBaselineBindings') AND name = N'FK_PostureBaselineBindings_ScopedBaseline'
)
    ALTER TABLE dbo.PostureBaselineBindings WITH CHECK
        ADD CONSTRAINT FK_PostureBaselineBindings_ScopedBaseline FOREIGN KEY
            (TenantId, WorkspaceId, ProjectId, DesignationId)
GO

