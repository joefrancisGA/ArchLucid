/* FND-137: derived per-project revalidation bindings and reverse lookup keys (application-maintained projection). */
IF OBJECT_ID(N'dbo.RiskExceptionConditionalRevalidationBindings', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.RiskExceptionConditionalRevalidationBindings
    (
        TenantId UNIQUEIDENTIFIER NOT NULL,
        WorkspaceId UNIQUEIDENTIFIER NOT NULL,
        ProjectId UNIQUEIDENTIFIER NOT NULL,
        RiskExceptionId UNIQUEIDENTIFIER NOT NULL,
        FindingId NVARCHAR(200) NOT NULL,
        ControlId NVARCHAR(200) NOT NULL,
        ResourceId UNIQUEIDENTIFIER NOT NULL,
        SurfaceTokensJson NVARCHAR(4000) NOT NULL,
        ExpiresAtUtc DATETIMEOFFSET(7) NOT NULL,
        PolicyRevision NVARCHAR(200) NOT NULL,
        CONSTRAINT PK_RiskExceptionConditionalRevalidationBindings PRIMARY KEY
            (TenantId, WorkspaceId, ProjectId, RiskExceptionId),
        CONSTRAINT FK_RiskExceptionConditionalRevalidationBindings_Exception FOREIGN KEY
            (RiskExceptionId, TenantId, WorkspaceId, ProjectId, FindingId)
            REFERENCES dbo.RiskExceptions (RiskExceptionId, TenantId, WorkspaceId, ProjectId, FindingId) ON DELETE CASCADE,
        CONSTRAINT CK_RiskExceptionConditionalRevalidationBindings_Surfaces CHECK
            (ISJSON(SurfaceTokensJson) = 1 AND DATALENGTH(SurfaceTokensJson) <= 4000)
    );
END;
GO

IF OBJECT_ID(N'dbo.RiskExceptionConditionalRevalidationKeys', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.RiskExceptionConditionalRevalidationKeys
    (
        TenantId UNIQUEIDENTIFIER NOT NULL,
        WorkspaceId UNIQUEIDENTIFIER NOT NULL,
        ProjectId UNIQUEIDENTIFIER NOT NULL,
        KeyKind TINYINT NOT NULL,
        KeyValue NVARCHAR(512) NOT NULL,
        RiskExceptionId UNIQUEIDENTIFIER NOT NULL,
        CONSTRAINT PK_RiskExceptionConditionalRevalidationKeys PRIMARY KEY
            (TenantId, WorkspaceId, ProjectId, KeyKind, KeyValue, RiskExceptionId),
        CONSTRAINT FK_RiskExceptionConditionalRevalidationKeys_Binding FOREIGN KEY
            (TenantId, WorkspaceId, ProjectId, RiskExceptionId)
            REFERENCES dbo.RiskExceptionConditionalRevalidationBindings
                (TenantId, WorkspaceId, ProjectId, RiskExceptionId) ON DELETE CASCADE,
        CONSTRAINT CK_RiskExceptionConditionalRevalidationKeys_Kind CHECK (KeyKind BETWEEN 1 AND 4)
    );
    CREATE INDEX IX_RiskExceptionConditionalRevalidationKeys_Lookup
        ON dbo.RiskExceptionConditionalRevalidationKeys (TenantId, WorkspaceId, ProjectId, KeyKind, KeyValue);
END;
GO