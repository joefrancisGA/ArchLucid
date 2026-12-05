/* FND-110: append-only supersession metadata; never mutates sealed assessments. */
IF OBJECT_ID(N'dbo.AssessmentCorrectionSupersessions', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AssessmentCorrectionSupersessions
    (
        TenantId UNIQUEIDENTIFIER NOT NULL,
        WorkspaceId UNIQUEIDENTIFIER NOT NULL,
        ProjectId UNIQUEIDENTIFIER NOT NULL,
        SupersessionId UNIQUEIDENTIFIER NOT NULL,
        OriginalAssessmentId UNIQUEIDENTIFIER NOT NULL,
        RecordedAtUtc DATETIMEOFFSET(7) NOT NULL,
        RowFingerprint BINARY(32) NOT NULL,
        RowJson NVARCHAR(MAX) NOT NULL,
        CONSTRAINT PK_AssessmentCorrectionSupersessions PRIMARY KEY (TenantId, WorkspaceId, ProjectId, SupersessionId),
        CONSTRAINT CK_AssessmentCorrectionSupersessions_Json CHECK (ISJSON(RowJson) = 1 AND DATALENGTH(RowJson) <= 65536)
    );

    CREATE INDEX IX_AssessmentCorrectionSupersessions_Original
        ON dbo.AssessmentCorrectionSupersessions (TenantId, WorkspaceId, ProjectId, OriginalAssessmentId, RecordedAtUtc);
END;
GO