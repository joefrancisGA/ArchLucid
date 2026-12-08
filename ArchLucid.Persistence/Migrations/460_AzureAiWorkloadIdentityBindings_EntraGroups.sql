/* FND-186 optional: persist Entra direct-group node ids on materialized AI workload identity bindings. */
IF OBJECT_ID(N'dbo.AzureAiWorkloadIdentityBindings', N'U') IS NOT NULL
   AND COL_LENGTH(N'dbo.AzureAiWorkloadIdentityBindings', N'EntraDirectGroupNodeIdsJson') IS NULL
BEGIN
    ALTER TABLE dbo.AzureAiWorkloadIdentityBindings
        ADD EntraDirectGroupNodeIdsJson NVARCHAR(MAX) NULL;
END;
GO