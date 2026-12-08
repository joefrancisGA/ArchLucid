using ArchLucid.Application.InfraEvidence;
using ArchLucid.Application.OperationalDependencies;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;

using FluentAssertions;

using static ArchLucid.Core.InfraEvidence.Temporal.MaintenanceWindowInstantClassification;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class MaintenanceCapturePlacementResolverTests
{
    private static readonly DateTimeOffset Capture = new(2026, 10, 1, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void ResolveFromPolicy_places_capture_inside_single_maintenance_window()
    {
        OperationalPolicyWindow window = new(Capture.AddHours(-1), Capture.AddHours(1));
        OperationalSafetyPolicy policy = new(MaintenanceWindows: [window]);
        OperationalDependencyScope scope = new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        PinnedOperationalSafetyPolicy pinned = OperationalSafetyPolicyRules.Resolve(
            scope,
            "arm:/subscriptions/test/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa",
            new VersionedOperationalSafetyPolicy(Guid.NewGuid(), policy),
            null);

        Placement placement = MaintenanceCapturePlacementResolver.ResolveFromPolicy(pinned, Capture);

        placement.Should().Be(Placement.InsideSingleWindow);
    }

    [Fact]
    public void ResolveFromPolicy_returns_outside_when_policy_is_unavailable()
    {
        OperationalDependencyScope scope = new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        PinnedOperationalSafetyPolicy pinned = OperationalSafetyPolicyRules.Resolve(
            scope,
            "arm:/subscriptions/test/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa",
            null,
            null,
            unavailableReason: "stored-policy-cannot-be-validated");

        MaintenanceCapturePlacementResolver.ResolveFromPolicy(pinned, Capture)
            .Should().Be(Placement.OutsideAllWindows);
    }

    [Fact]
    public void ResolveFromPolicy_returns_outside_when_capture_is_after_all_windows()
    {
        OperationalPolicyWindow window = new(Capture.AddHours(-3), Capture.AddHours(-1));
        OperationalSafetyPolicy policy = new(MaintenanceWindows: [window]);
        OperationalDependencyScope scope = new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        PinnedOperationalSafetyPolicy pinned = OperationalSafetyPolicyRules.Resolve(
            scope,
            "arm:/subscriptions/test/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa",
            new VersionedOperationalSafetyPolicy(Guid.NewGuid(), policy),
            null);

        MaintenanceCapturePlacementResolver.ResolveFromPolicy(pinned, Capture)
            .Should().Be(Placement.OutsideAllWindows);
    }

    [Fact]
    public void TryResolveCaptureInstant_normalizes_header_capture_to_utc()
    {
        AzureInventorySnapshotRecord header = new()
        {
            SnapshotId = Guid.NewGuid(),
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
            PackageId = Guid.NewGuid(),
            CapturedUtc = Capture.UtcDateTime,
            CaptureStatus = AzureInventoryCaptureStatus.Succeeded,
            DurationMs = 1_000,
        };

        bool resolved = MaintenanceCapturePlacementResolver.TryResolveCaptureInstant(header, out DateTimeOffset instant);

        resolved.Should().BeTrue();
        instant.Should().Be(Capture);
        instant.Offset.Should().Be(TimeSpan.Zero);
    }
}