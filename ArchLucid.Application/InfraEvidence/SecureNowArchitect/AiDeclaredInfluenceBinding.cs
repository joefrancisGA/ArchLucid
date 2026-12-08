using ArchLucid.Core.InfraEvidence;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

public sealed class AiDeclaredInfluenceBinding
{
    public Guid AssertionId
    {
        get;
        init;
    }

    public Guid WorkloadCloudResourceId
    {
        get;
        init;
    }

    public string WorkloadAzureResourceId
    {
        get;
        init;
    } = string.Empty;

    public string SourceLabel
    {
        get;
        init;
    } = string.Empty;

    public DateTime ExpirationUtc
    {
        get;
        init;
    }

    public ProvenanceKind ProvenanceKind { get; } = ProvenanceKind.HumanAssertion;
}