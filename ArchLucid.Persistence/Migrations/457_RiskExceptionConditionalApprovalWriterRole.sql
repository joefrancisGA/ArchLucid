/* FND-136: least-privilege role for append-only conditional approval history (separate from ArchLucidApp). */
IF DATABASE_PRINCIPAL_ID(N'ArchLucidConditionalApprovalWriter') IS NULL
    CREATE ROLE [ArchLucidConditionalApprovalWriter] AUTHORIZATION [dbo];
GO

IF OBJECT_ID(N'dbo.RiskExceptionConditionalApprovals', N'U') IS NOT NULL
BEGIN
    GRANT SELECT, INSERT ON OBJECT::dbo.RiskExceptionConditionalApprovals TO [ArchLucidConditionalApprovalWriter];
    DENY UPDATE, DELETE ON OBJECT::dbo.RiskExceptionConditionalApprovals TO [ArchLucidConditionalApprovalWriter];
END;
GO