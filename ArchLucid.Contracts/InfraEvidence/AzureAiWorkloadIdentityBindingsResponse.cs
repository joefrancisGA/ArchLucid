namespace ArchLucid.Contracts.InfraEvidence;

public sealed class AzureAiWorkloadIdentityBindingsResponse
{
    public Guid SnapshotId
    {
        get;
        set;
    }

    public IReadOnlyList<AzureAiWorkloadIdentityBindingSummary> Items
    {
        get;
        set;
    } = [];
}