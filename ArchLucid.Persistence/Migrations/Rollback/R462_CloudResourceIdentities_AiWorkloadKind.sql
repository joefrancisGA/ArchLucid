IF COL_LENGTH(N'dbo.CloudResourceIdentities', N'AiWorkloadKind') IS NOT NULL
BEGIN
    ALTER TABLE dbo.CloudResourceIdentities DROP COLUMN AiWorkloadKind;
END;
GO