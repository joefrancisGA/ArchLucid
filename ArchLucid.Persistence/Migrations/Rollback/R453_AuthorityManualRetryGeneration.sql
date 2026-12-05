-- Do not downgrade while a manually reopened Authority delivery is still active.
IF EXISTS (SELECT 1 FROM dbo.AuthorityPipelineWorkOutbox
           WHERE ManualRetryGeneration IS NOT NULL AND ProcessedUtc IS NULL AND DeadLetteredUtc IS NULL)
    THROW 51000, 'Drain or cancel active Authority manual retries before rolling back.', 1;
GO
DROP INDEX IF EXISTS IX_AuthorityPipelineWorkOutbox_ScopedRun ON dbo.AuthorityPipelineWorkOutbox;
ALTER TABLE dbo.AuthorityPipelineWorkOutbox DROP COLUMN IF EXISTS ManualRetryGeneration;
GO
