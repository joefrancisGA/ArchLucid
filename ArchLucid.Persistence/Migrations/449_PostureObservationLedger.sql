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
            REFERENCES dbo.AzureInventorySnapshots (SnapshotId) ON DELETE CASCADE,
        CONSTRAINT CK_PostureObservations_Json CHECK (ISJSON(ObservationJson) = 1)
    );
    CREATE INDEX IX_PostureObservations_Window
        ON dbo.PostureObservations (TenantId, WorkspaceId, ProjectId, SubscriptionId, EffectiveUtc DESC);
    CREATE INDEX IX_PostureObservations_Snapshot ON dbo.PostureObservations (SnapshotId);
END;
GO

-- Bind each designation to the baseline identity and the exact same scope.
IF NOT EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.AzureInventoryBaselines')
        AND name = N'UX_AzureInventoryBaselines_PostureBindingScope'
)
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX UX_AzureInventoryBaselines_PostureBindingScope
        ON dbo.AzureInventoryBaselines (TenantId, WorkspaceId, ProjectId, BaselineId);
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

IF NOT EXISTS
(
    SELECT 1 FROM sys.foreign_keys
    WHERE parent_object_id = OBJECT_ID(N'dbo.PostureBaselineBindings')
        AND name = N'FK_PostureBaselineBindings_Designation'
)
BEGIN
    -- Snapshot retirement already deletes its designations before deleting the snapshot.
    ALTER TABLE dbo.PostureBaselineBindings WITH CHECK
        ADD CONSTRAINT FK_PostureBaselineBindings_Designation FOREIGN KEY
            (TenantId, WorkspaceId, ProjectId, DesignationId)
            REFERENCES dbo.AzureInventoryBaselines
                (TenantId, WorkspaceId, ProjectId, BaselineId) ON DELETE CASCADE;
END;
GO
