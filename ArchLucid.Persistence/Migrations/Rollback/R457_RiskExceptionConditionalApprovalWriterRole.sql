IF OBJECT_ID(N'dbo.RiskExceptionConditionalApprovals', N'U') IS NOT NULL
BEGIN
    IF DATABASE_PRINCIPAL_ID(N'ArchLucidConditionalApprovalWriter') IS NOT NULL
    BEGIN
        REVOKE SELECT, INSERT ON OBJECT::dbo.RiskExceptionConditionalApprovals FROM [ArchLucidConditionalApprovalWriter];
        REVOKE UPDATE, DELETE ON OBJECT::dbo.RiskExceptionConditionalApprovals FROM [ArchLucidConditionalApprovalWriter];
    END;
END;
GO

IF DATABASE_PRINCIPAL_ID(N'ArchLucidConditionalApprovalWriter') IS NOT NULL
    DROP ROLE [ArchLucidConditionalApprovalWriter];
GO