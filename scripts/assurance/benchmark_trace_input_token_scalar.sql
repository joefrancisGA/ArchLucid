/*
  TB-931 follow-up. Use a disposable SQL Server session.
  Only a connection-local temp table is populated. No product schema or data is read or changed.
  Capture STATISTICS IO/TIME messages with the SQL Server version and settings below.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;

SELECT @@VERSION AS EngineVersion, DB_NAME() AS DatabaseName,
       (SELECT compatibility_level FROM sys.databases WHERE name = DB_NAME()) AS CompatibilityLevel;

CREATE TABLE #TraceInputTokenFixture (
    RunId int NOT NULL,
    TraceSequence int NOT NULL,
    InputTokenCount int NULL,
    TraceJson nvarchar(max) NOT NULL,
    PRIMARY KEY CLUSTERED (RunId, TraceSequence)
);

WITH Digits(n) AS (
    SELECT n FROM (VALUES (0),(1),(2),(3),(4),(5),(6),(7),(8),(9)) AS d(n)
), Fixture(n) AS (
    SELECT a.n + 10*b.n + 100*c.n + 1000*d.n + 10000*e.n
    FROM Digits AS a CROSS JOIN Digits AS b CROSS JOIN Digits AS c
        CROSS JOIN Digits AS d CROSS JOIN Digits AS e
)
INSERT INTO #TraceInputTokenFixture (RunId, TraceSequence, InputTokenCount, TraceJson)
SELECT n / 2500, n,
       CASE WHEN n % 10 IN (0, 1) THEN NULL ELSE 1 + n % 2000 END,
       CONCAT(
           CONVERT(nvarchar(max), N'{"detail":"'), REPLICATE(N'x', 3800), N'"',
           CASE n % 10
               WHEN 0 THEN N''
               WHEN 1 THEN N',"inputTokenCount":"unknown"'
               ELSE CONCAT(N',"inputTokenCount":', 1 + n % 2000)
           END,
           N'}')
FROM Fixture WHERE n < 20000;

CREATE NONCLUSTERED INDEX IX_TraceInputTokenFixture_TypedSummary
    ON #TraceInputTokenFixture (RunId, TraceSequence) INCLUDE (InputTokenCount);

DECLARE @RunId int = 3;
DECLARE @MatchedCount bigint;
SELECT @MatchedCount = COUNT_BIG(*) FROM #TraceInputTokenFixture WHERE RunId = @RunId;

IF @MatchedCount <> 2500 OR EXISTS (
    SELECT TraceSequence, TRY_CONVERT(int, JSON_VALUE(TraceJson, '$.inputTokenCount'))
    FROM #TraceInputTokenFixture WHERE RunId = @RunId
    EXCEPT
    SELECT TraceSequence, InputTokenCount FROM #TraceInputTokenFixture WHERE RunId = @RunId
)
    THROW 51000, 'Trace fixture did not produce equivalent, nonempty typed and JSON results.', 1;

DECLARE @JsonSum bigint, @TypedSum bigint;
-- Warm both projections without flushing or modifying any server-wide cache.
SELECT @JsonSum = SUM(CONVERT(bigint, TRY_CONVERT(int, JSON_VALUE(TraceJson, '$.inputTokenCount'))))
FROM #TraceInputTokenFixture WHERE RunId = @RunId OPTION (MAXDOP 1);
SELECT @TypedSum = SUM(CONVERT(bigint, InputTokenCount))
FROM #TraceInputTokenFixture WHERE RunId = @RunId OPTION (MAXDOP 1);
IF @JsonSum IS NULL OR @TypedSum IS NULL OR @JsonSum <> @TypedSum
    THROW 51001, 'Comparison did not produce the same non-null token sum.', 1;

SELECT @MatchedCount AS MatchingRows, @TypedSum AS EqualTokenSum;

-- Alternate order to reduce warm-cache/order bias. The selected label precedes that query's statistics.
DECLARE @Sample int = 0;
WHILE @Sample < 8
BEGIN
    IF @Sample % 4 IN (0, 3)
    BEGIN
        PRINT CONCAT('Pair ', @Sample / 2 + 1, ': json');
        SET STATISTICS IO ON;
        SET STATISTICS TIME ON;
        SELECT @JsonSum = SUM(CONVERT(bigint, TRY_CONVERT(int, JSON_VALUE(TraceJson, '$.inputTokenCount'))))
        FROM #TraceInputTokenFixture WHERE RunId = @RunId OPTION (MAXDOP 1);
        SET STATISTICS TIME OFF;
        SET STATISTICS IO OFF;
    END
    ELSE
    BEGIN
        PRINT CONCAT('Pair ', @Sample / 2 + 1, ': typed');
        SET STATISTICS IO ON;
        SET STATISTICS TIME ON;
        SELECT @TypedSum = SUM(CONVERT(bigint, InputTokenCount))
        FROM #TraceInputTokenFixture WHERE RunId = @RunId OPTION (MAXDOP 1);
        SET STATISTICS TIME OFF;
        SET STATISTICS IO OFF;
    END;
    -- The first pair runs JSON first, the next typed first, then repeats.
    SET @Sample += 1;
END;

DROP TABLE #TraceInputTokenFixture;
