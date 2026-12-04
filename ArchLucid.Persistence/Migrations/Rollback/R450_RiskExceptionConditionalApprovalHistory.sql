/* No automatic removal of captured evidence. An empty, unused projection can be rolled back. */
IF OBJECT_ID(N'dbo.RiskExceptionConditionalApprovals', N'U') IS NOT NULL
BEGIN
    IF EXISTS (SELECT 1 FROM dbo.RiskExceptionConditionalApprovals)
        THROW 51000, 'Conditional approval history must be retained. Use a forward fix.', 1;

    DROP TABLE dbo.RiskExceptionConditionalApprovals;
END;
GO
IF EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.RiskExceptions') AND name = N'UX_RiskExceptions_ConditionalApprovalScope')
    DROP INDEX UX_RiskExceptions_ConditionalApprovalScope ON dbo.RiskExceptions;
GO
