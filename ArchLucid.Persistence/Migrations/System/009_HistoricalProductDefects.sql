/* FND-108: global product defects and required corrected-image bindings. System catalog only. */
IF OBJECT_ID(N'dbo.HistoricalProductDefects', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.HistoricalProductDefects
    (
        DefectId UNIQUEIDENTIFIER NOT NULL,
        Status NVARCHAR(32) NOT NULL,
        ComponentKind NVARCHAR(32) NOT NULL,
        ComponentId NVARCHAR(128) NOT NULL,
        AffectedVersionsJson NVARCHAR(MAX) NOT NULL,
        AffectedSha256Json NVARCHAR(MAX) NOT NULL,
        Severity NVARCHAR(32) NOT NULL,
        CorrectedVersion NVARCHAR(128) NOT NULL,
        CorrectedSha256 CHAR(64) NOT NULL,
        CreatedBy NVARCHAR(128) NOT NULL,
        CreatedUtc DATETIMEOFFSET(7) NOT NULL,
        ConfirmedBy NVARCHAR(128) NULL,
        ConfirmedUtc DATETIMEOFFSET(7) NULL,
        CONSTRAINT PK_HistoricalProductDefects PRIMARY KEY (DefectId),
        CONSTRAINT CK_HistoricalProductDefects_Status CHECK (Status IN (N'Draft', N'Confirmed')),
        CONSTRAINT CK_HistoricalProductDefects_Json CHECK (ISJSON(AffectedVersionsJson) = 1 AND ISJSON(AffectedSha256Json) = 1),
        CONSTRAINT CK_HistoricalProductDefects_Confirm CHECK (
            (Status = N'Draft' AND ConfirmedBy IS NULL AND ConfirmedUtc IS NULL)
            OR (Status = N'Confirmed' AND ConfirmedBy IS NOT NULL AND ConfirmedUtc IS NOT NULL))
    );
END;
GO

IF OBJECT_ID(N'dbo.HistoricalProductDefectImages', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.HistoricalProductDefectImages
    (
        DefectId UNIQUEIDENTIFIER NOT NULL,
        Product NVARCHAR(32) NOT NULL,
        Mode NVARCHAR(32) NOT NULL,
        ImageId NVARCHAR(71) NOT NULL,
        EngineBuild NVARCHAR(128) NOT NULL,
        RuntimeVersion NVARCHAR(128) NOT NULL,
        DependencyVersion NVARCHAR(128) NOT NULL,
        ConfigurationVersion NVARCHAR(128) NOT NULL,
        OutputSchema NVARCHAR(128) NOT NULL,
        CanonicalizationVersion NVARCHAR(128) NOT NULL,
        CONSTRAINT PK_HistoricalProductDefectImages PRIMARY KEY (DefectId, Product),
        CONSTRAINT FK_HistoricalProductDefectImages_Defect FOREIGN KEY (DefectId)
            REFERENCES dbo.HistoricalProductDefects (DefectId),
        CONSTRAINT CK_HistoricalProductDefectImages_Product CHECK (Product IN (N'ArchLucid', N'SecureNow'))
    );
END;
GO