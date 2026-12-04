/* FND-136: separately retained versions, with no legacy backfill or application writer. */
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.RiskExceptions') AND name = N'UX_RiskExceptions_ConditionalApprovalScope')
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX UX_RiskExceptions_ConditionalApprovalScope
        ON dbo.RiskExceptions (RiskExceptionId, TenantId, WorkspaceId, ProjectId, FindingId);
END;
GO

IF OBJECT_ID(N'dbo.RiskExceptionConditionalApprovals', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.RiskExceptionConditionalApprovals
    (
        RiskExceptionId UNIQUEIDENTIFIER NOT NULL,
        TenantId UNIQUEIDENTIFIER NOT NULL,
        WorkspaceId UNIQUEIDENTIFIER NOT NULL,
        ProjectId UNIQUEIDENTIFIER NOT NULL,
        FindingId NVARCHAR(200) NOT NULL,
        Revision INT NOT NULL,
        PreviousRevision INT NULL,
        SchemaVersion INT NOT NULL,
        BasisJson NVARCHAR(MAX) NOT NULL,
        BasisHash BINARY(32) NOT NULL,
        CONSTRAINT PK_RiskExceptionConditionalApprovals PRIMARY KEY (RiskExceptionId, Revision),
        CONSTRAINT FK_RiskExceptionConditionalApprovals_Exception FOREIGN KEY
            (RiskExceptionId, TenantId, WorkspaceId, ProjectId, FindingId)
            REFERENCES dbo.RiskExceptions (RiskExceptionId, TenantId, WorkspaceId, ProjectId, FindingId) ON DELETE CASCADE,
        CONSTRAINT FK_RiskExceptionConditionalApprovals_Previous FOREIGN KEY (RiskExceptionId, PreviousRevision)
            REFERENCES dbo.RiskExceptionConditionalApprovals (RiskExceptionId, Revision),
        CONSTRAINT CK_RiskExceptionConditionalApprovals_Sequence CHECK
            ((Revision = 1 AND PreviousRevision IS NULL) OR
             (Revision > 1 AND PreviousRevision IS NOT NULL AND PreviousRevision = Revision - 1)),
        CONSTRAINT CK_RiskExceptionConditionalApprovals_Bounded CHECK
            (SchemaVersion > 0 AND ISJSON(BasisJson) = 1 AND DATALENGTH(BasisJson) <= 32768)
    );
END;
GO

IF DATABASE_PRINCIPAL_ID(N'ArchLucidApp') IS NOT NULL
BEGIN
    DENY INSERT, UPDATE, DELETE ON OBJECT::dbo.RiskExceptionConditionalApprovals TO [ArchLucidApp];
END;
GO
