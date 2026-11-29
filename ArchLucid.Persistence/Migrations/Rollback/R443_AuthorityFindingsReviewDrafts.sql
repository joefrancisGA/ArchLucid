-- Disable pre-seal review before downgrade. Never delete pending or historical review evidence.
IF OBJECT_ID(N'dbo.AuthorityFindingsReviewDrafts', N'U') IS NOT NULL
BEGIN
    IF EXISTS (SELECT 1 FROM dbo.AuthorityFindingsReviewDrafts)
        THROW 50000, 'Cannot remove retained Authority findings review drafts.', 1;

    DROP TABLE dbo.AuthorityFindingsReviewDrafts;
END;
GO
