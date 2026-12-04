/* FND-136: reserve the canonical runtime role before provisioning can add a member. */
IF DATABASE_PRINCIPAL_ID(N'ArchLucidApp') IS NULL
    CREATE ROLE [ArchLucidApp] AUTHORIZATION [dbo];
GO

GRANT SELECT ON OBJECT::dbo.RiskExceptionConditionalApprovals TO [ArchLucidApp];
DENY INSERT, UPDATE, DELETE ON OBJECT::dbo.RiskExceptionConditionalApprovals TO [ArchLucidApp];
GO
