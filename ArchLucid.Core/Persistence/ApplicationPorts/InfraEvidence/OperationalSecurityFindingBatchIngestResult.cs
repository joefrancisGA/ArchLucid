namespace ArchLucid.Persistence.InfraEvidence;

public sealed class OperationalSecurityFindingBatchIngestResult
{
    public IReadOnlyList<OperationalSecurityFindingIngestItemResult> Items
    {
        get;
        init;
    } = [];

    public int IngestedCount
    {
        get;
        init;
    }

    public int DeduplicatedCount
    {
        get;
        init;
    }

    public int FailedCount
    {
        get;
        init;
    }
}