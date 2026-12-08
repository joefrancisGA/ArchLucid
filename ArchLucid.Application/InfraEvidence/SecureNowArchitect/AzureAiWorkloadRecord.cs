using ArchLucid.Core.InfraEvidence;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

public sealed class AzureAiWorkloadRecord
{
    public AzureInventoryResourceRecord Resource
    {
        get;
        init;
    } = null!;

    public AzureAiWorkloadKind Kind
    {
        get;
        init;
    }
}