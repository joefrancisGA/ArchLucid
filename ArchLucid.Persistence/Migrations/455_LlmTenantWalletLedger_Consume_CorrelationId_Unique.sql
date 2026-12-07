-- ASPECTS-47583: make wallet consume ledger rows idempotent on correlation id per tenant.
IF NOT EXISTS (
    SELECT 1
    FROM sys.indexes
    WHERE name = N'UX_LlmTenantWalletLedger_Consume_CorrelationId'
      AND object_id = OBJECT_ID(N'dbo.LlmTenantWalletLedger'))
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX UX_LlmTenantWalletLedger_Consume_CorrelationId
        ON dbo.LlmTenantWalletLedger (TenantId, CorrelationId)
        WHERE EntryType = N'Consume';
END;
GO