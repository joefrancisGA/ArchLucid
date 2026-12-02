-- Receipts are part of sealed item and root hashes. Do not drop them from an evidence-bearing database.
IF COL_LENGTH(N'dbo.AuditEvidenceSnapshotItems', N'VerificationProvenanceJson') IS NOT NULL
BEGIN
    EXEC sys.sp_executesql N'
        IF EXISTS (SELECT 1 FROM dbo.AuditEvidenceSnapshotItems WHERE VerificationProvenanceJson IS NOT NULL)
            THROW 51000, ''Cannot remove hash-bound audit evidence verification receipts.'', 1;';

    ALTER TABLE dbo.AuditEvidenceSnapshotItems DROP COLUMN VerificationProvenanceJson;
END;
GO
