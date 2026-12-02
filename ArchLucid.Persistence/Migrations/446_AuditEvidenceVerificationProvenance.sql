-- FND-071: Optional canonical receipts on newly collected evidence rows. No historical backfill.
IF COL_LENGTH(N'dbo.AuditEvidenceSnapshotItems', N'VerificationProvenanceJson') IS NULL
BEGIN
    ALTER TABLE dbo.AuditEvidenceSnapshotItems ADD VerificationProvenanceJson NVARCHAR(4000) NULL;
END;
GO
