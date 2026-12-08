-- Rollback for 455_LlmTenantWalletLedger_Consume_CorrelationId_Unique.sql
IF EXISTS (
    SELECT 1
    FROM sys.indexes
    WHERE name = N'UX_LlmTenantWalletLedger_Consume_CorrelationId'
      AND object_id = OBJECT_ID(N'dbo.LlmTenantWalletLedger'))
    DROP INDEX UX_LlmTenantWalletLedger_Consume_CorrelationId ON dbo.LlmTenantWalletLedger;
GO