-- Read-only preflight. Use only from an authorized routed tenant catalog.
-- Results are observations, not authorization to migrate or change a journal.
SET NOCOUNT ON;

DECLARE @journal int = OBJECT_ID(N'dbo.SchemaVersions', N'U'),
        @sources int = OBJECT_ID(N'dbo.HistoricalImpactSources', N'U'),
        @components int = OBJECT_ID(N'dbo.HistoricalImpactComponents', N'U');

SELECT SYSUTCDATETIME() AS CheckedUtc, DB_NAME() AS CatalogName,
       @journal AS JournalObjectId, @sources AS SourcesObjectId, @components AS ComponentsObjectId;

IF @journal IS NULL
   OR COALESCE(HAS_PERMS_BY_NAME(N'dbo.SchemaVersions', N'OBJECT', N'SELECT'), 0) <> 1
BEGIN
    SELECT N'unknown-journal-not-readable' AS ObservedShape;
    RETURN;
END;

-- The legacy review-drafts migration has a separate identity despite sharing 443.
-- Only an exact bare filename or exact dot-qualified resource suffix is accepted.
DECLARE @old int, @current int, @drafts int;
;WITH matches AS (
    SELECT CASE
        WHEN ScriptName = N'443_HistoricalImpactIndex.sql'
          OR RIGHT(ScriptName, LEN(N'.443_HistoricalImpactIndex.sql')) = N'.443_HistoricalImpactIndex.sql' THEN N'legacy-index'
        WHEN ScriptName = N'447_HistoricalImpactIndex.sql'
          OR RIGHT(ScriptName, LEN(N'.447_HistoricalImpactIndex.sql')) = N'.447_HistoricalImpactIndex.sql' THEN N'current-index'
        WHEN ScriptName = N'443_AuthorityFindingsReviewDrafts.sql'
          OR RIGHT(ScriptName, LEN(N'.443_AuthorityFindingsReviewDrafts.sql')) = N'.443_AuthorityFindingsReviewDrafts.sql' THEN N'review-drafts'
        END AS Kind
    FROM dbo.SchemaVersions
    WHERE ScriptName IN (
              N'443_HistoricalImpactIndex.sql',
              N'447_HistoricalImpactIndex.sql',
              N'443_AuthorityFindingsReviewDrafts.sql'
          )
       OR ScriptName LIKE N'%.443_HistoricalImpactIndex.sql'
       OR ScriptName LIKE N'%.447_HistoricalImpactIndex.sql'
       OR ScriptName LIKE N'%.443_AuthorityFindingsReviewDrafts.sql'
)
SELECT @old = COUNT(CASE WHEN Kind = N'legacy-index' THEN 1 END),
       @current = COUNT(CASE WHEN Kind = N'current-index' THEN 1 END),
       @drafts = COUNT(CASE WHEN Kind = N'review-drafts' THEN 1 END)
FROM matches;

SELECT @old AS LegacyIndex443Entries, @current AS CurrentIndex447Entries,
       @drafts AS UnrelatedReviewDrafts443Entries,
       CASE
           WHEN @old > 1 OR @current > 1 THEN N'unknown-duplicate-index-identity'
           WHEN @old = 0 AND @current = 0 AND @sources IS NULL AND @components IS NULL THEN N'no-visible-index-evidence'
           WHEN @old + @current = 0 OR @sources IS NULL OR @components IS NULL THEN N'unknown-journal-or-object-mismatch'
           WHEN @old = 1 AND @current = 0 THEN N'visible-legacy-443-only'
           WHEN @old = 1 AND @current = 1 THEN N'visible-legacy-443-and-current-447'
           ELSE N'visible-current-447-only'
       END AS ObservedShape;
