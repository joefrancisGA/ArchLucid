/* FND-138/FND-139: durable condition-validity lifecycle and reconsideration episodes. */
IF OBJECT_ID(N'dbo.RiskExceptionConditionalLifecycleSnapshots', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.RiskExceptionConditionalLifecycleSnapshots
    (
        TenantId UNIQUEIDENTIFIER NOT NULL,
        WorkspaceId UNIQUEIDENTIFIER NOT NULL,
        ProjectId UNIQUEIDENTIFIER NOT NULL,
        RiskExceptionId UNIQUEIDENTIFIER NOT NULL,
        FindingId NVARCHAR(200) NOT NULL,
        OutcomeWire NVARCHAR(64) NOT NULL,
        FindingSuppressed BIT NOT NULL,
        EvaluatedAtUtc DATETIMEOFFSET(7) NOT NULL,
        ApprovalRevision INT NULL,
        CONSTRAINT PK_RiskExceptionConditionalLifecycleSnapshots PRIMARY KEY
            (TenantId, WorkspaceId, ProjectId, RiskExceptionId),
        CONSTRAINT FK_RiskExceptionConditionalLifecycleSnapshots_Exception FOREIGN KEY
            (RiskExceptionId, TenantId, WorkspaceId, ProjectId, FindingId)
            REFERENCES dbo.RiskExceptions (RiskExceptionId, TenantId, WorkspaceId, ProjectId, FindingId) ON DELETE CASCADE,
        CONSTRAINT CK_RiskExceptionConditionalLifecycleSnapshots_Outcome CHECK
            (OutcomeWire IN (
                'covered', 'review-required', 'evidence-insufficient', 'expired',
                'legacy-unverified', 'unauthorized', 'out-of-scope'))
    );
END;
GO

IF OBJECT_ID(N'dbo.RiskExceptionConditionalReconsiderationEpisodes', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.RiskExceptionConditionalReconsiderationEpisodes
    (
        TenantId UNIQUEIDENTIFIER NOT NULL,
        WorkspaceId UNIQUEIDENTIFIER NOT NULL,
        ProjectId UNIQUEIDENTIFIER NOT NULL,
        EpisodeId UNIQUEIDENTIFIER NOT NULL,
        RiskExceptionId UNIQUEIDENTIFIER NOT NULL,
        FindingId NVARCHAR(200) NOT NULL,
        OpenedAtUtc DATETIMEOFFSET(7) NOT NULL,
        ClosedAtUtc DATETIMEOFFSET(7) NULL,
        EscalatedAtUtc DATETIMEOFFSET(7) NULL,
        NoticeObligation TINYINT NOT NULL,
        CONSTRAINT PK_RiskExceptionConditionalReconsiderationEpisodes PRIMARY KEY
            (TenantId, WorkspaceId, ProjectId, EpisodeId),
        CONSTRAINT FK_RiskExceptionConditionalReconsiderationEpisodes_Exception FOREIGN KEY
            (RiskExceptionId, TenantId, WorkspaceId, ProjectId, FindingId)
            REFERENCES dbo.RiskExceptions (RiskExceptionId, TenantId, WorkspaceId, ProjectId, FindingId) ON DELETE CASCADE,
        CONSTRAINT CK_RiskExceptionConditionalReconsiderationEpisodes_Notice CHECK (NoticeObligation BETWEEN 0 AND 2)
    );

    CREATE INDEX IX_RiskExceptionConditionalReconsiderationEpisodes_Open
        ON dbo.RiskExceptionConditionalReconsiderationEpisodes
            (TenantId, WorkspaceId, ProjectId, RiskExceptionId, OpenedAtUtc)
        WHERE ClosedAtUtc IS NULL;
END;
GO