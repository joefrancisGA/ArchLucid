IF COL_LENGTH(N'dbo.CloudResourceIdentities', N'AiWorkloadKind') IS NOT NULL
    ALTER TABLE dbo.CloudResourceIdentities DROP COLUMN AiWorkloadKind;
GO