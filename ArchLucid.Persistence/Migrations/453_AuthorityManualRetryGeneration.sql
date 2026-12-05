-- A manual retry keeps the original delivery and pins it to the current Runs.RetryCount.
IF COL_LENGTH(N'dbo.AuthorityPipelineWorkOutbox', N'ManualRetryGeneration') IS NULL
    ALTER TABLE dbo.AuthorityPipelineWorkOutbox ADD ManualRetryGeneration int NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.AuthorityPipelineWorkOutbox')
               AND name = N'IX_AuthorityPipelineWorkOutbox_ScopedRun')
    CREATE INDEX IX_AuthorityPipelineWorkOutbox_ScopedRun
        ON dbo.AuthorityPipelineWorkOutbox(TenantId, WorkspaceId, ProjectId, RunId);
GO
