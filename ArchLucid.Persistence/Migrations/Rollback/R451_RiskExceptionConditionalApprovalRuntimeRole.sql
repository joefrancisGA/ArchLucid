/* Reverse FND-136 table privileges. Keep ArchLucidApp; other migrations own the role. */
IF DATABASE_PRINCIPAL_ID(N'ArchLucidApp') IS NOT NULL
    AND OBJECT_ID(N'dbo.RiskExceptionConditionalApprovals', N'U') IS NOT NULL
BEGIN
    REVOKE SELECT ON OBJECT::dbo.RiskExceptionConditionalApprovals FROM [ArchLucidApp];
    REVOKE INSERT, UPDATE, DELETE ON OBJECT::dbo.RiskExceptionConditionalApprovals FROM [ArchLucidApp];
END;
GO
