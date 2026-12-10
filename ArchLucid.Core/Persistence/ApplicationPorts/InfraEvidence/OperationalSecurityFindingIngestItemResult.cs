namespace ArchLucid.Persistence.InfraEvidence;

public sealed class OperationalSecurityFindingIngestItemResult
{
    public int Index
    {
        get;
        init;
    }

    public bool Succeeded
    {
        get;
        init;
    }

    public bool WasDeduplicated
    {
        get;
        init;
    }

    public Guid? FindingId
    {
        get;
        init;
    }

    public string? ErrorMessage
    {
        get;
        init;
    }
}