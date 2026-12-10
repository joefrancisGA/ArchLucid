using System.Text.Json;

using ArchLucid.Application.InfraEvidence.RemediationInstances;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.InfraEvidence;

using Moq;

using Xunit;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class RemediationDeploymentProofReaderTests
{
    [Theory]
    [InlineData("same", "current")]
    [InlineData("changed", "stale")]
    [InlineData("foreign", "unknown")]
    [InlineData("redacted", "unknown")]
    [InlineData("ambiguous", "unknown")]
    [InlineData("partial", "unknown")]
    [InlineData("same-inventory-different-artifact", "unknown")]
    [InlineData("wrong-receipt-snapshot", null)]
    public async Task Readback_requires_exact_advisory_proof_and_one_current_scoped_inventory_artifact(
        string scenario, string? expected)
    {
        var scope = new ScopeContext { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        Guid oldSnapshot = Guid.NewGuid(), newSnapshot = Guid.NewGuid(), cloudResource = Guid.NewGuid(), rowId = Guid.NewGuid();
        const string subscription = "fixture-subscription";
        var captured = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);
        string verified = new('a', 64), different = new('b', 64);
        var instance = new RemediationInstanceRecord
        {
            TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId, ProjectId = scope.ProjectId,
            CloudResourceId = cloudResource, VerificationSnapshotId = oldSnapshot,
            VerificationResultJson = JsonSerializer.Serialize(new
            {
                passed = true, verificationSnapshotId = scenario == "wrong-receipt-snapshot" ? newSnapshot : oldSnapshot,
                verifiedDeploymentArtifactSha256 = verified,
            }),
        };
        var repository = new Mock<IAzureInventorySnapshotRepository>(MockBehavior.Strict);
        repository.Setup(x => x.TryGetBySnapshotIdAsync(scope, oldSnapshot, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Header(oldSnapshot, captured));
        bool sameInventory = scenario == "same-inventory-different-artifact";
        var latest = Header(sameInventory ? oldSnapshot : newSnapshot, sameInventory ? captured : captured.AddHours(1),
            scenario == "foreign", scenario == "partial");
        repository.Setup(x => x.ListSnapshotsAsync(scope, 1, 2, subscription, It.IsAny<CancellationToken>()))
            .ReturnsAsync((new AzureInventorySnapshotRecord[] { latest }, 1));
        var observed = new AzureInventoryResourcePropertyReadModel
        {
            ResourceRowId = rowId, PropertyKey = AdvisoryRemediationEvidence.ObservedDeployedArtifactProperty,
            PropertyValue = scenario == "same" ? verified : different, IsRedacted = scenario == "redacted",
        };
        repository.Setup(x => x.ListResourcesAndPropertiesByCloudResourceIdsAsync(scope, latest.SnapshotId,
                It.Is<IReadOnlyList<Guid>>(ids => ids.Count == 1 && ids[0] == cloudResource), It.IsAny<CancellationToken>()))
            .ReturnsAsync((new AzureInventoryResourceRecord[] { new()
            {
                TenantId = scope.TenantId, SnapshotId = latest.SnapshotId, ResourceRowId = rowId,
                CloudResourceId = cloudResource, SubscriptionId = subscription,
            } }, scenario == "ambiguous" ? new[] { observed, observed } : new[] { observed }));

        var result = await RemediationDeploymentProofReader.ReadAsync(repository.Object, scope, instance, CancellationToken.None);
        Assert.Equal(expected, result?.State);

        if (expected is null)
            repository.VerifyNoOtherCalls();
        else
        {
            Assert.Equal(verified, result!.VerifiedArtifactSha256);
            Assert.Equal(expected switch { "current" => verified, "stale" => different, _ => null }, result.ObservedArtifactSha256);
            Assert.Equal(expected is "current" or "stale" ? latest.CapturedUtc : null, result.ObservedUtc);
        }

        AzureInventorySnapshotRecord Header(Guid snapshotId, DateTime at, bool foreign = false, bool partial = false) => new()
        {
            TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId, ProjectId = foreign ? Guid.NewGuid() : scope.ProjectId,
            SnapshotId = snapshotId, CapturedUtc = at, SubscriptionId = subscription,
            CaptureStatus = partial ? AzureInventoryCaptureStatus.Partial : AzureInventoryCaptureStatus.Succeeded,
        };
    }
}
