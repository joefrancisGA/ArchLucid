using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;

namespace ArchLucid.Persistence.InfraEvidence;

public sealed class AzureInventorySnapshotMaterializeResult
{
    /// <summary>Terminal analysis outcome, distinct from the capture result. Null if capture did not commit.</summary>
    public string? PostMaterializationAnalysisOutcome { get; init; }

    public bool Succeeded
    {
        get;
        init;
    }

    public AzureInventoryCaptureStatus CaptureStatus
    {
        get;
        init;
    }

    public int ResourceCount
    {
        get;
        init;
    }

    public int RelationshipCount
    {
        get;
        init;
    }

    public byte[]? ContentHashSha256
    {
        get;
        init;
    }

    public string? ErrorMessage
    {
        get;
        init;
    }

    /// <summary>Scoped snapshot coherence band after materialize classification, when computed.</summary>
    public string? ScopedSnapshotTemporalCoherenceBand { get; init; }

    /// <summary>Stable reason token from scoped temporal classification, when computed.</summary>
    public string? ScopedSnapshotTemporalCoherenceReason { get; init; }

    /// <summary>Disposition from bounded temporal reconciliation after materialize.</summary>
    public string? TemporalRecollectionDisposition { get; init; }

    /// <summary>Refresh attempts consumed during reconciliation, when run.</summary>
    public int? TemporalRecollectionAttempts { get; init; }

    /// <summary>Maintenance-window placement for the capture instant when operational safety settings were available.</summary>
    public string? MaintenanceCapturePlacement { get; init; }

    /// <summary>Rows in <c>arm-resource-documents.json</c> when the package included forensic ARM JSON (inventory FND-187).</summary>
    public int ForensicArmResourceDocumentCount { get; init; }

    /// <summary>Forensic rows with non-empty <c>DocumentJson</c> after package and optional blob hydration.</summary>
    public int ForensicArmResourceDocumentHydratedCount { get; init; }
}

public interface IAzureInventorySnapshotMaterializer
{
    Task<AzureInventorySnapshotMaterializeResult> TryMaterializePackageAsync(
        ScopeContext scope,
        Guid snapshotId,
        Guid packageId,
        byte[] packageBytes,
        AzureInventoryCaptureMethod captureMethod,
        string? collectorVersion,
        CancellationToken cancellationToken = default);
}
