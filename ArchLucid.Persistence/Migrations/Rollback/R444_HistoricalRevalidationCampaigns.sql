/* Roll back campaign metadata only. Original analyses and artifact archives are not touched. */
DROP TABLE IF EXISTS dbo.HistoricalRevalidationResults;
GO
DROP TABLE IF EXISTS dbo.HistoricalRevalidationCampaigns;
GO
