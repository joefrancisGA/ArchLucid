using ArchLucid.Core.InfraEvidence;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

public sealed class InventoryPrivilegePathGraphSnapshot
{
    public IReadOnlyDictionary<string, List<PrivilegePathEdge>> OutgoingEdges
    {
        get;
        init;
    } = new Dictionary<string, List<PrivilegePathEdge>>();

    public IReadOnlyDictionary<string, AzureInventoryResourceRecord> ResourcesByArmId
    {
        get;
        init;
    } = new Dictionary<string, AzureInventoryResourceRecord>();

    public IReadOnlyDictionary<Guid, IReadOnlyList<AzureInventoryTagReadModel>> TagsByResourceRowId
    {
        get;
        init;
    } = new Dictionary<Guid, IReadOnlyList<AzureInventoryTagReadModel>>();

    public IReadOnlyDictionary<Guid, IReadOnlyList<AzureInventoryResourcePropertyReadModel>> PropertiesByResourceRowId
    {
        get;
        init;
    } = new Dictionary<Guid, IReadOnlyList<AzureInventoryResourcePropertyReadModel>>();

    public IReadOnlyDictionary<string, string> ManagedIdentityPrincipalByArmId
    {
        get;
        init;
    } = new Dictionary<string, string>();

    public IReadOnlyList<AiDeclaredInfluenceBinding> DeclaredInfluenceBindings
    {
        get;
        init;
    } = [];
}