/* FND-185 optional: persist explorer AI workload wire name on tenant-wide cloud resource identity. */
IF COL_LENGTH(N'dbo.CloudResourceIdentities', N'AiWorkloadKind') IS NULL
BEGIN
    ALTER TABLE dbo.CloudResourceIdentities
        ADD AiWorkloadKind NVARCHAR(64) NULL;
END;
GO

UPDATE dbo.CloudResourceIdentities
SET AiWorkloadKind = CASE
    WHEN ResourceType = N'Microsoft.CognitiveServices/accounts' THEN N'cognitiveServicesAccount'
    WHEN ResourceType = N'Microsoft.MachineLearningServices/workspaces' THEN N'machineLearningWorkspace'
    WHEN ResourceType = N'Microsoft.Search/searchServices' THEN N'aiSearchService'
    ELSE AiWorkloadKind
END
WHERE AiWorkloadKind IS NULL
  AND ResourceType IS NOT NULL;
GO