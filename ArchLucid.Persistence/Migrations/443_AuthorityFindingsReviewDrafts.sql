IF OBJECT_ID(N'dbo.AuthorityFindingsReviewDrafts', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AuthorityFindingsReviewDrafts (
        TenantId UNIQUEIDENTIFIER NOT NULL,
        WorkspaceId UNIQUEIDENTIFIER NOT NULL,
        ProjectId UNIQUEIDENTIFIER NOT NULL,
        RunId UNIQUEIDENTIFIER NOT NULL,
        DraftId UNIQUEIDENTIFIER NOT NULL,
        DraftJson NVARCHAR(MAX) NOT NULL,
        CONSTRAINT PK_AuthorityFindingsReviewDrafts PRIMARY KEY (TenantId, WorkspaceId, ProjectId, RunId, DraftId),
        CONSTRAINT CK_AuthorityFindingsReviewDrafts_Json CHECK (ISJSON(DraftJson) = 1)
    );
END;

IF DATABASE_PRINCIPAL_ID(N'ArchLucidApp') IS NOT NULL
    DENY UPDATE, DELETE ON dbo.AuthorityFindingsReviewDrafts TO [ArchLucidApp];
GO
