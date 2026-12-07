IF OBJECT_ID(N'dbo.InventoryChangeDeliveryCheckpointApplied', N'U') IS NOT NULL
BEGIN
    DROP TABLE dbo.InventoryChangeDeliveryCheckpointApplied;
END;
GO