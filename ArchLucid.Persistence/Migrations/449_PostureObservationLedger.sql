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
            REFERENCES dbo.AzureInventoryBaselines
                (TenantId, WorkspaceId, ProjectId, DesignationId)
    );
    CREATE INDEX IX_PostureBaselineBindings_Observation
        ON dbo.PostureBaselineBindings (TenantId, WorkspaceId, ProjectId, SubscriptionId, SnapshotId, ProjectionSha256);
END;
GO
