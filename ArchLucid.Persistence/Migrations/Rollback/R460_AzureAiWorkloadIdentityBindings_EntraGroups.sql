IF OBJECT_ID(N'dbo.AzureAiWorkloadIdentityBindings', N'U') IS NOT NULL
   AND COL_LENGTH(N'dbo.AzureAiWorkloadIdentityBindings', N'EntraDirectGroupNodeIdsJson') IS NOT NULL
    ALTER TABLE dbo.AzureAiWorkloadIdentityBindings DROP COLUMN EntraDirectGroupNodeIdsJson;
GO