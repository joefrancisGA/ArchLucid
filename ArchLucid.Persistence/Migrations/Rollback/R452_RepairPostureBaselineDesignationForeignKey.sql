/* Reverse the scoped baseline FK repair. Ledger tables stay with 449. */
IF EXISTS (
    SELECT 1 FROM sys.foreign_keys
    WHERE parent_object_id = OBJECT_ID(N'dbo.PostureBaselineBindings')
      AND name = N'FK_PostureBaselineBindings_ScopedBaseline'
)
    ALTER TABLE dbo.PostureBaselineBindings DROP CONSTRAINT FK_PostureBaselineBindings_ScopedBaseline;
GO

IF EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.AzureInventoryBaselines') AND name = N'UX_AzureInventoryBaselines_PostureScope'
)
    DROP INDEX UX_AzureInventoryBaselines_PostureScope ON dbo.AzureInventoryBaselines;
GO

IF OBJECT_ID(N'dbo.PostureBaselineBindings', N'U') IS NOT NULL
    AND COL_LENGTH(N'dbo.AzureInventoryBaselines', N'DesignationId') IS NOT NULL
    AND NOT EXISTS (
        SELECT 1 FROM sys.foreign_keys
        WHERE parent_object_id = OBJECT_ID(N'dbo.PostureBaselineBindings')
          AND name = N'FK_PostureBaselineBindings_Designation'
    )
    ALTER TABLE dbo.PostureBaselineBindings WITH CHECK
        ADD CONSTRAINT FK_PostureBaselineBindings_Designation FOREIGN KEY
            (TenantId, WorkspaceId, ProjectId, DesignationId)
            REFERENCES dbo.AzureInventoryBaselines (TenantId, WorkspaceId, ProjectId, DesignationId);
GO
