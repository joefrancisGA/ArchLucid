using System.Text.Json;

using ArchLucid.Application.InfraEvidence;
using ArchLucid.Application.InfraEvidence.SecureNowArchitect;
using ArchLucid.Contracts.Analysis;
using ArchLucid.Contracts.InfraEvidence;
using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.InfraEvidence.AnalyticalCapabilities;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.BlobStore;
using ArchLucid.Persistence.InfraEvidence;
using ArchLucid.Persistence.Orchestration.AnalysisRecovery;

using Microsoft.Extensions.Logging.Abstractions;

using Moq;

namespace ArchLucid.Application.Tests.InfraEvidence;

[Trait("Category", "Unit")]
public sealed class Fnd115SecureNowStoredConflictCitationTests
{
    [Theory]
    [InlineData("false", false, "distinct", true, true, true)]
    [InlineData("true", false, "distinct", true, false, false)]
    [InlineData("false", true, "distinct", true, false, false)]
    [InlineData("false", false, "missing", true, true, false)]
    [InlineData("false", false, "reused", true, true, false)]
    [InlineData("false", false, "distinct", false, true, false)]
    public async Task SecureNow_uses_only_retained_explicit_nonredacted_observations(
        string secondValue, bool secondRedacted, string locatorState, bool hasContentHash, bool hasConflict, bool canCite)
    {
        ScopeContext scope = new() { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        DateTime captured = new(2026, 11, 29, 14, 0, 0, DateTimeKind.Utc);
        Guid snapshotId = Guid.NewGuid();
        Guid first = Guid.NewGuid();
        Guid second = Guid.NewGuid();
        Guid resourceIdentity = Guid.NewGuid();
        Guid trueRow = Guid.Parse("10000000-0000-0000-0000-000000000001");
        Guid laterTrueRow = Guid.Parse("10000000-0000-0000-0000-000000000002");
        Guid falseRow = locatorState switch
        {
            "missing" => Guid.Empty,
            "reused" => trueRow,
            _ => Guid.Parse("10000000-0000-0000-0000-000000000003"),
        };
        AzureInventorySnapshotRecord header = new()
        {
            TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId, ProjectId = scope.ProjectId,
            SnapshotId = snapshotId, PackageId = Guid.NewGuid(), CapturedUtc = captured,
            CaptureStatus = AzureInventoryCaptureStatus.Succeeded, CompletenessScore = 1m, ContentHashSha256 = hasContentHash ? new byte[32] : null,
        };
        AzureInventorySnapshotDetailReadModel inventory = new()
        {
            Header = header,
            Resources = [Resource(first), Resource(second)],
            Properties =
            [
                new() { PropertyRowId = laterTrueRow, ResourceRowId = first, PropertyKey = "allowBlobPublicAccess", PropertyValue = "true" },
                new() { PropertyRowId = falseRow, ResourceRowId = second, PropertyKey = "AllowBlobPublicAccess",
                    PropertyValue = secondValue, IsRedacted = secondRedacted },
                new() { PropertyRowId = trueRow, ResourceRowId = first, PropertyKey = "allowBlobPublicAccess", PropertyValue = "true" },
            ],
        };
        Assert.DoesNotContain("propertyRowId", JsonSerializer.Serialize(inventory.Properties, JsonSerializerOptions.Web));

        var registry = new AnalyticalCapabilityRegistry(
        [
            new(new(FourRealityDriftEngine.CapabilityRelease, typeof(FourRealityDriftEngine).Module.ModuleVersionId),
                FourRealityDriftEngine.DescribeAnalyticalCapability()),
        ]);
        var collector = FourRealityDriftResourceCoverage.TryCreate(registry, scope, snapshotId, inventory);
        Assert.NotNull(collector);
        Assert.Null(FourRealityDriftResourceCoverage.TryCreate(registry, scope, Guid.NewGuid(), inventory));
        var (_, detail) = collector.Assess(CancellationToken.None);
        Assert.NotNull(detail);
        Assert.Equal(snapshotId, detail.EvidenceArtifactId);
        Dictionary<string, string> stored = [];
        Mock<IArtifactBlobStore> blobs = new();
        blobs.SetupGet(store => store.CanWrite).Returns(true);
        blobs.Setup(store => store.TryGetExistingUriAsync("artifact-contents", It.IsAny<string>(), CancellationToken.None))
            .Returns((string _, string key, CancellationToken _) => Task.FromResult<string?>(stored.ContainsKey(key) ? key : null));
        blobs.Setup(store => store.WriteAsync("artifact-contents", It.IsAny<string>(), It.IsAny<string>(), CancellationToken.None))
            .Returns((string _, string key, string value, CancellationToken _) =>
            {
                stored.Add(key, value);
                return Task.FromResult(key);
            });
        blobs.Setup(store => store.ReadAsync(It.IsAny<string>(), CancellationToken.None))
            .Returns((string key, CancellationToken _) => Task.FromResult(stored.GetValueOrDefault(key)));
        var artifact = new SecureNowResourceCoverageArtifact(blobs.Object, NullLogger<SecureNowResourceCoverageArtifact>.Instance);
        var pin = ProjectSnapshotScopeKey.Create(ProjectScopeKey.From(scope), snapshotId);
        string? digest = await artifact.TryWriteAsync(pin, detail, CancellationToken.None);
        Assert.NotNull(digest);
        var reread = await artifact.TryReadAsync(pin, digest, CancellationToken.None);
        Assert.NotNull(reread);
        var other = ProjectSnapshotScopeKey.Create(ProjectScopeKey.Create(scope.TenantId, scope.WorkspaceId, Guid.NewGuid()), snapshotId);
        Assert.Null(await artifact.TryReadAsync(other, digest, CancellationToken.None));
        var otherTenant = ProjectSnapshotScopeKey.Create(ProjectScopeKey.Create(Guid.NewGuid(), scope.WorkspaceId, scope.ProjectId), snapshotId);
        Assert.Null(await artifact.TryReadAsync(otherTenant, digest, CancellationToken.None));
        var otherSnapshot = ProjectSnapshotScopeKey.Create(ProjectScopeKey.From(scope), Guid.NewGuid());
        Assert.Null(await artifact.TryReadAsync(otherSnapshot, digest, CancellationToken.None));

        var summary = SecureNowPathAnalysisCoverage.Evaluate(header, new SecureNowAnalysisRecoveryJob { Outcome = "succeeded" },
            null, null, true, false, false, false, captured.AddMinutes(1), 24, resourceCoverage: reread);
        Assert.Equal(hasConflict, summary.ReasonCodes.Contains("unresolved_evidence_conflict"));
        Assert.False(summary.CanAssertAbsence);
        Assert.Equal(hasConflict ? 1 : 0, detail.Rows.Count(row => row.Reason == "unresolved_evidence_conflict"));
        Assert.All(reread.Rows, row => Assert.Null(row.FindingCount));
        var diagram = new InfraEvidenceMermaidPreviewResponse { SnapshotId = snapshotId, ResourceCoverage = reread };
        string payload = JsonSerializer.Serialize(diagram, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.Equal(hasConflict, payload.Contains("unresolved_evidence_conflict", StringComparison.Ordinal));
        Assert.Equal(canCite, payload.Contains("azureStorageConflict", StringComparison.Ordinal));
        if (canCite)
        {
            var row = Assert.Single(reread.Rows, r => r.Reason == "unresolved_evidence_conflict");
            Assert.Equal(new AzureStorageConflictEvidence(trueRow, falseRow), row.AzureStorageConflict);
            Assert.DoesNotContain(laterTrueRow.ToString("D"), payload);
            var storedKey = Assert.Single(stored.Keys);
            stored[storedKey] = stored[storedKey].Replace(trueRow.ToString("D"), Guid.NewGuid().ToString("D"), StringComparison.Ordinal);
            Assert.Null(await artifact.TryReadAsync(pin, digest, CancellationToken.None));
        }
        else
        {
            Assert.All(reread.Rows, row => Assert.Null(row.AzureStorageConflict));
        }

        AzureInventoryResourceRecord Resource(Guid rowId) => new()
        {
            ResourceRowId = rowId,
            TenantId = scope.TenantId,
            SnapshotId = snapshotId,
            CloudResourceId = resourceIdentity,
            AzureResourceId = "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa",
            ResourceType = "Microsoft.Storage/storageAccounts",
        };
    }
}
