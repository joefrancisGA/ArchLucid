using ArchLucid.Core.InfraEvidence;

namespace ArchLucid.Application.OperationalDependencies;

/// <summary>Source-level materialization limits, not service-specific observation receipts.</summary>
internal sealed record OperationalDependencyDiscovery(bool PartialCollection, bool PermissionGap, bool UnsupportedResources)
{
    internal static OperationalDependencyDiscovery Read(AzureInventorySnapshotDetailReadModel snapshot)
    {
        AzureInventorySnapshotRecord header = snapshot.Header;
        IReadOnlyList<string> warnings = AzureInventorySnapshotCompletenessWarningsJson.Deserialize(header.CompletenessWarningsJson);
        return new OperationalDependencyDiscovery(
            header.CaptureStatus != AzureInventoryCaptureStatus.Succeeded || header.ErrorCount != 0
            || header.WarningCount != 0 || warnings.Count != 0 || header.WarningCount != warnings.Count,
            warnings.Any(warning => warning.Contains("insufficient-permission", StringComparison.OrdinalIgnoreCase)
                || warning.Contains("permission-denied", StringComparison.OrdinalIgnoreCase)),
            snapshot.Resources.Any(resource => resource.IsUnknownType));
    }
}
