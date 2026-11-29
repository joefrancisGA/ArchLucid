/* FND-108: separate immutable campaign plans and metadata for corrected historical revalidation. */
IF OBJECT_ID(N'dbo.HistoricalRevalidationCampaigns', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.HistoricalRevalidationCampaigns
    (
        TenantId UNIQUEIDENTIFIER NOT NULL,
        WorkspaceId UNIQUEIDENTIFIER NOT NULL,
        ProjectId UNIQUEIDENTIFIER NOT NULL,
        CampaignId UNIQUEIDENTIFIER NOT NULL,
        RequestHash BINARY(32) NOT NULL,
        PlanJson NVARCHAR(MAX) NOT NULL,
        CONSTRAINT PK_HistoricalRevalidationCampaigns PRIMARY KEY (TenantId, WorkspaceId, ProjectId, CampaignId),
        CONSTRAINT CK_HistoricalRevalidationCampaigns_Json CHECK (ISJSON(PlanJson) = 1 AND DATALENGTH(PlanJson) <= 1048576)
    );
END;
GO
IF OBJECT_ID(N'dbo.HistoricalRevalidationResults', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.HistoricalRevalidationResults
    (
        TenantId UNIQUEIDENTIFIER NOT NULL,
        WorkspaceId UNIQUEIDENTIFIER NOT NULL,
        ProjectId UNIQUEIDENTIFIER NOT NULL,
        CampaignId UNIQUEIDENTIFIER NOT NULL,
        ItemId UNIQUEIDENTIFIER NOT NULL,
        ResultJson NVARCHAR(MAX) NOT NULL,
        CONSTRAINT PK_HistoricalRevalidationResults PRIMARY KEY (TenantId, WorkspaceId, ProjectId, CampaignId, ItemId),
        CONSTRAINT FK_HistoricalRevalidationResults_Campaign FOREIGN KEY (TenantId, WorkspaceId, ProjectId, CampaignId)
            REFERENCES dbo.HistoricalRevalidationCampaigns (TenantId, WorkspaceId, ProjectId, CampaignId) ON DELETE CASCADE,
        CONSTRAINT CK_HistoricalRevalidationResults_Json CHECK (ISJSON(ResultJson) = 1 AND DATALENGTH(ResultJson) <= 524288)
    );
END;
GO
