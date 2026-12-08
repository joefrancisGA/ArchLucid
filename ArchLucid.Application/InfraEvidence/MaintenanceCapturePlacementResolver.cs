using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.InfraEvidence.Temporal;
using ArchLucid.Core.Scoping;

using static ArchLucid.Core.InfraEvidence.Temporal.MaintenanceWindowInstantClassification;

namespace ArchLucid.Application.InfraEvidence;

/// <summary>Maps operational-safety maintenance windows to temporal recollection placement for a capture instant.</summary>
internal static class MaintenanceCapturePlacementResolver
{
    internal static async Task<Placement> ResolveProjectDefaultAsync(
        OperationalSafetyPolicySettings settings,
        DateTimeOffset captureInstantUtc,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(settings);

        OperationalSafetySettingsView view = await settings.ReadAsync(serviceId: null, cancellationToken);
        return ResolveFromPolicy(view.Effective, captureInstantUtc);
    }

    internal static Placement ResolveFromPolicy(PinnedOperationalSafetyPolicy policy, DateTimeOffset captureInstantUtc)
    {
        ArgumentNullException.ThrowIfNull(policy);

        if (policy.UnavailableReason is not null)
            return Placement.OutsideAllWindows;

        IReadOnlyList<OperationalPolicyWindow>? windows = policy.Effective.MaintenanceWindows;

        if (windows is null || windows.Count == 0)
            return Placement.OutsideAllWindows;

        WindowBounds[] bounds = windows
            .Where(window => window is not null)
            .Select(window => new WindowBounds(window.FromUtc, window.ToUtc))
            .ToArray();

        return Classify(bounds, captureInstantUtc);
    }

    internal static bool TryResolveCaptureInstant(
        AzureInventorySnapshotRecord header,
        out DateTimeOffset captureInstantUtc)
    {
        ArgumentNullException.ThrowIfNull(header);
        captureInstantUtc = default;

        if (header.CapturedUtc is not DateTime captured)
            return false;

        DateTime capturedUtc = DateTime.SpecifyKind(captured, DateTimeKind.Utc);
        captureInstantUtc = new DateTimeOffset(capturedUtc, TimeSpan.Zero);

        return true;
    }

    internal static ProjectScopeKey ToProjectScope(ScopeContext scope) =>
        ProjectScopeKey.Create(scope.TenantId, scope.WorkspaceId, scope.ProjectId);
}