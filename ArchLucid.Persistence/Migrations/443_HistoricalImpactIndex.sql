/* FND-107: derived, immutable dependency projections with source retention and scope-triple lookup. */
IF OBJECT_ID(N'dbo.HistoricalImpactSources', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.HistoricalImpactSources
    (
        TenantId UNIQUEIDENTIFIER NOT NULL,
        WorkspaceId UNIQUEIDENTIFIER NOT NULL,
        ProjectId UNIQUEIDENTIFIER NOT NULL,
        Product TINYINT NOT NULL,
        SourceId UNIQUEIDENTIFIER NOT NULL,
        RunId UNIQUEIDENTIFIER NULL,
        SnapshotId UNIQUEIDENTIFIER NULL,
        ProjectionSha256 BINARY(32) NOT NULL,
        ProjectionJson NVARCHAR(MAX) NOT NULL,
        HasIncompleteLineage BIT NOT NULL,
        CONSTRAINT PK_HistoricalImpactSources PRIMARY KEY (TenantId, WorkspaceId, ProjectId, Product, SourceId),
        CONSTRAINT FK_HistoricalImpactSources_Reviews FOREIGN KEY (RunId) REFERENCES dbo.Reviews (RunId) ON DELETE CASCADE,
        CONSTRAINT FK_HistoricalImpactSources_AzureInventorySnapshots FOREIGN KEY (SnapshotId)
            REFERENCES dbo.AzureInventorySnapshots (SnapshotId) ON DELETE CASCADE,
        CONSTRAINT CK_HistoricalImpactSources_Parent CHECK (
            (Product = 1 AND RunId IS NOT NULL AND RunId = SourceId AND SnapshotId IS NULL)
            OR (Product = 2 AND SnapshotId IS NOT NULL AND SnapshotId = SourceId AND RunId IS NULL)),
        CONSTRAINT CK_HistoricalImpactSources_Json CHECK (ISJSON(ProjectionJson) = 1)
    );
    CREATE INDEX IX_HistoricalImpactSources_RunId ON dbo.HistoricalImpactSources (RunId) WHERE RunId IS NOT NULL;
    CREATE INDEX IX_HistoricalImpactSources_SnapshotId ON dbo.HistoricalImpactSources (SnapshotId) WHERE SnapshotId IS NOT NULL;
END;
GO
IF OBJECT_ID(N'dbo.HistoricalImpactComponents', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.HistoricalImpactComponents
    (
        TenantId UNIQUEIDENTIFIER NOT NULL,
        WorkspaceId UNIQUEIDENTIFIER NOT NULL,
        ProjectId UNIQUEIDENTIFIER NOT NULL,
        Product TINYINT NOT NULL,
        ComponentKind TINYINT NOT NULL,
        ComponentIdSha256 BINARY(32) NOT NULL,
        SourceId UNIQUEIDENTIFIER NOT NULL,
        CONSTRAINT PK_HistoricalImpactComponents PRIMARY KEY
            (TenantId, WorkspaceId, ProjectId, Product, ComponentKind, ComponentIdSha256, SourceId),
        CONSTRAINT FK_HistoricalImpactComponents_Source FOREIGN KEY (TenantId, WorkspaceId, ProjectId, Product, SourceId)
            REFERENCES dbo.HistoricalImpactSources (TenantId, WorkspaceId, ProjectId, Product, SourceId) ON DELETE CASCADE
    );
    CREATE INDEX IX_HistoricalImpactComponents_Source
        ON dbo.HistoricalImpactComponents (TenantId, WorkspaceId, ProjectId, Product, SourceId);
END;
GO
