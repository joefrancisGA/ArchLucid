-- FND-124: durable inventory change delivery checkpoint (single stream per project subscription).

IF OBJECT_ID(N'dbo.InventoryChangeDeliveryCheckpointApplied', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.InventoryChangeDeliveryCheckpointApplied
    (
        TenantId UNIQUEIDENTIFIER NOT NULL,
        WorkspaceId UNIQUEIDENTIFIER NOT NULL,
        ProjectId UNIQUEIDENTIFIER NOT NULL,
        SubscriptionId NVARCHAR(128) NOT NULL,
        Ordinal INT NOT NULL,
        ObservationId NVARCHAR(128) NOT NULL,
        Payload NVARCHAR(MAX) NOT NULL,
        CONSTRAINT PK_InventoryChangeDeliveryCheckpointApplied
            PRIMARY KEY (TenantId, WorkspaceId, ProjectId, SubscriptionId, Ordinal),
        CONSTRAINT UQ_InventoryChangeDeliveryCheckpointApplied_Observation
            UNIQUE (TenantId, WorkspaceId, ProjectId, SubscriptionId, ObservationId)
    );
END;
GO