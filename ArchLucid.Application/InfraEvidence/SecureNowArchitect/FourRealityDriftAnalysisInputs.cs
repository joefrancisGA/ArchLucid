using ArchLucid.Contracts.Architecture;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Persistence.InfraEvidence;

namespace ArchLucid.Application.InfraEvidence.SecureNowArchitect;

public sealed class FourRealityDriftAnalysisInputs
{
    internal FourRealityDriftResourceCoverage? ResourceCoverage { get; init; }

    internal AzureInventorySnapshotDetailReadModel? CurrentEvidenceSnapshot { get; init; }

    internal IReadOnlyDictionary<Guid, FourRealityAccessPosture> PriorInventoryPosturesByCloudResourceId { get; init; } =
        new Dictionary<Guid, FourRealityAccessPosture>();

    public AzureInventorySnapshotDetailReadModel CurrentSnapshot
    {
        get;
        init;
    } = null!;

    public IReadOnlyDictionary<Guid, IReadOnlyDictionary<string, string>> PriorPropertiesByCloudResourceId
    {
        get;
        init;
    } = new Dictionary<Guid, IReadOnlyDictionary<string, string>>();

    public Guid? InventoryDiffId
    {
        get;
        init;
    }

    public IReadOnlyList<AzureInventoryChangeRecord> DiffChanges
    {
        get;
        init;
    } = [];

    public DiagramInfrastructureReconciliationResult? DiagramReconciliation
    {
        get;
        init;
    }

    public IReadOnlyList<SecurityEvidencePathRecord> SourcePaths
    {
        get;
        init;
    } = [];

    public IReadOnlyDictionary<Guid, IReadOnlyList<SecurityEvidencePathHopRecord>> HopsByPathId
    {
        get;
        init;
    } = new Dictionary<Guid, IReadOnlyList<SecurityEvidencePathHopRecord>>();
}
