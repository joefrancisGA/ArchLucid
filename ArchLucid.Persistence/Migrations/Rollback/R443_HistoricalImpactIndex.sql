/* FND-107: drops only the rebuildable impact index, not retained analysis or provenance. */
DROP TABLE IF EXISTS dbo.HistoricalImpactComponents;
GO
DROP TABLE IF EXISTS dbo.HistoricalImpactSources;
GO
