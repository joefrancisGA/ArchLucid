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
            REFERENCES dbo.AzureInventorySnapshots (SnapshotId) ON DELETE CASCADE,
        CONSTRAINT CK_PostureObservations_Json CHECK (ISJSON(ObservationJson) = 1)
    );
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
    BEGIN TRY
        -- Compile the online statement in a child batch so edition error 1712 reaches this CATCH.
        EXEC sys.sp_executesql N'CREATE UNIQUE INDEX UX_AzureInventoryBaselines_PostureScope
            ON dbo.AzureInventoryBaselines (TenantId, WorkspaceId, ProjectId, BaselineId)
            WITH (ONLINE = ON);';
    END TRY
    BEGIN CATCH
        IF ERROR_NUMBER() <> 1712 THROW;

        -- Fallback for SKUs/editions that don't support ONLINE index builds.
        -- If this path is taken on large catalogs, run during a low-traffic window to minimize blocking.
        IF NOT EXISTS (
            SELECT 1 FROM sys.indexes
            WHERE object_id = OBJECT_ID(N'dbo.AzureInventoryBaselines') AND name = N'UX_AzureInventoryBaselines_PostureScope'
        )
            CREATE UNIQUE INDEX UX_AzureInventoryBaselines_PostureScope
                ON dbo.AzureInventoryBaselines (TenantId, WorkspaceId, ProjectId, BaselineId);
    END CATCH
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
            REFERENCES dbo.AzureInventoryBaselines (TenantId, WorkspaceId, ProjectId, BaselineId) ON DELETE CASCADE;
GO

IF EXISTS (
    SELECT 1 FROM sys.foreign_keys
    WHERE parent_object_id = OBJECT_ID(N'dbo.PostureBaselineBindings')
        AND name = N'FK_PostureBaselineBindings_ScopedBaseline'
        AND (is_disabled = 1 OR is_not_trusted = 1)
)
    ALTER TABLE dbo.PostureBaselineBindings WITH CHECK CHECK CONSTRAINT FK_PostureBaselineBindings_ScopedBaseline;
GO

IF EXISTS (
    SELECT 1 FROM sys.foreign_keys
    WHERE parent_object_id = OBJECT_ID(N'dbo.PostureBaselineBindings')
        AND name = N'FK_PostureBaselineBindings_Designation'
)
    ALTER TABLE dbo.PostureBaselineBindings DROP CONSTRAINT FK_PostureBaselineBindings_Designation;
GO
