/*
  R448: Rollback 448_ApprovedArchitectureRegistryEntries.sql — drop approved-architecture registry.
*/

IF OBJECT_ID(N'dbo.ApprovedArchitectureRegistryEntries', N'U') IS NOT NULL
BEGIN
    DROP TABLE dbo.ApprovedArchitectureRegistryEntries;
END;
GO
