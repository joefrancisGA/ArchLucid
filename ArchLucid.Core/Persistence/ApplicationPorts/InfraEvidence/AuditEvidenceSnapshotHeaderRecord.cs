namespace ArchLucid.Persistence.InfraEvidence;

/// <summary>Immutable point-in-time audit evidence collection run (references inventory snapshots; does not duplicate ARM JSON).</summary>
public sealed class AuditEvidenceSnapshotHeaderRecord
{
    private readonly IReadOnlyList<string> _subscriptionIds = [];
    private readonly IReadOnlyList<string> _failures = [];
    private readonly IReadOnlyList<string> _warnings = [];
    private readonly byte[] _evidenceHashSha256 = [];
    private readonly IReadOnlyList<Guid> _inventorySnapshotIds = [];

    public Guid AuditEvidenceSnapshotId
    {
        get;
        init;
    }

    public Guid AssessmentId
    {
        get;
        init;
    }

    public Guid TenantId
    {
        get;
        init;
    }

    public IReadOnlyList<string> SubscriptionIds
    {
        get => _subscriptionIds;
        init => _subscriptionIds = Snapshot(value);
    }

    public DateTime CollectionStartedUtc
    {
        get;
        init;
    }

    public DateTime CollectionCompletedUtc
    {
        get;
        init;
    }

    public string SelectorVersionsJson
    {
        get;
        init;
    } = "{}";

    public string FrameworkVersion
    {
        get;
        init;
    } = string.Empty;

    public string ControlCatalogVersion
    {
        get;
        init;
    } = string.Empty;

    public decimal Completeness
    {
        get;
        init;
    }

    public IReadOnlyList<string> Failures
    {
        get => _failures;
        init => _failures = Snapshot(value);
    }

    public IReadOnlyList<string> Warnings
    {
        get => _warnings;
        init => _warnings = Snapshot(value);
    }

    public byte[] EvidenceHashSha256
    {
        get => _evidenceHashSha256.ToArray();
        init => _evidenceHashSha256 = value.ToArray();
    }

    public IReadOnlyList<Guid> InventorySnapshotIds
    {
        get => _inventorySnapshotIds;
        init => _inventorySnapshotIds = Snapshot(value);
    }

    public DateTime CreatedUtc
    {
        get;
        init;
    }

    private static IReadOnlyList<T> Snapshot<T>(IReadOnlyList<T> values) =>
        values.Count == 0 ? [] : Array.AsReadOnly(values.ToArray());
}
