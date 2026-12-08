using ArchLucid.Core.InfraEvidence;
using ArchLucid.Core.InfraEvidence.Temporal;
using ArchLucid.Core.Scoping;
using FluentAssertions;

namespace ArchLucid.Core.Tests.InfraEvidence.Temporal;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class AzureInventorySnapshotTemporalProducerTests
{
    private static readonly DateTimeOffset Captured = new(2026, 8, 1, 14, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Classify_returns_unknown_when_captured_time_missing()
    {
        AzureInventorySnapshotRecord header = Header(missingCapturedUtc: true);

        ScopedSnapshotCoherenceAssessment assessment =
            AzureInventorySnapshotTemporalProducer.ClassifyMaterializedSnapshot(header, [Resource()]);

        assessment.Band.Should().Be(ScopedSnapshotCoherenceBand.Unknown);
        assessment.Reason.Should().Be(ScopedSnapshotCoherenceReasons.InvalidCollectionWindow);
    }

    [Fact]
    public void Classify_returns_unknown_when_resource_validity_not_proven()
    {
        AzureInventorySnapshotRecord header = Header(durationMs: 12_000);
        AzureInventoryResourceRecord resource = Resource();

        ScopedSnapshotCoherenceAssessment assessment =
            AzureInventorySnapshotTemporalProducer.ClassifyMaterializedSnapshot(header, [resource]);

        assessment.Band.Should().Be(ScopedSnapshotCoherenceBand.Unknown);
        assessment.Reason.Should().Be("missing-ambiguous-or-unproven-validity");
    }

    [Fact]
    public void Classify_is_deterministic_for_same_historical_inputs()
    {
        AzureInventorySnapshotRecord header = Header(durationMs: 5_000, captureVersion: "v2026.08");
        AzureInventoryResourceRecord resource = Resource();

        ScopedSnapshotCoherenceAssessment first =
            AzureInventorySnapshotTemporalProducer.ClassifyMaterializedSnapshot(header, [resource]);
        ScopedSnapshotCoherenceAssessment second =
            AzureInventorySnapshotTemporalProducer.ClassifyMaterializedSnapshot(header, [resource]);

        first.Should().BeEquivalentTo(second);
    }

    [Fact]
    public void Classify_returns_unknown_when_contributor_cap_exceeded()
    {
        AzureInventorySnapshotRecord header = Header(durationMs: 1);
        List<AzureInventoryResourceRecord> resources = Enumerable.Range(0, TemporalEvidenceLimits.MaximumRequirements + 1)
            .Select(_ => Resource())
            .ToList();

        ScopedSnapshotCoherenceAssessment assessment =
            AzureInventorySnapshotTemporalProducer.ClassifyMaterializedSnapshot(header, resources);

        assessment.Band.Should().Be(ScopedSnapshotCoherenceBand.Unknown);
        assessment.Reason.Should().Be(AzureInventorySnapshotTemporalProducer.ContributorCapExceededReason);
    }

    [Fact]
    public void BuildResourceContributors_rejects_foreign_scope_on_classify()
    {
        AzureInventorySnapshotRecord header = Header(durationMs: 1_000);
        ProjectSnapshotScopeKey scope = AzureInventorySnapshotTemporalProducer.ResolveScope(header);
        ScopedSnapshotCoherenceClassifier.ScopeCollectionWindow window =
            new(Captured, Captured.AddSeconds(10));

        TemporalObservation foreign = AzureInventorySnapshotTemporalProducer
            .BuildResourceContributors(scope, window, header, [Resource()])[0] with
        {
            Scope = ProjectSnapshotScopeKey.Create(
                ProjectScopeKey.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()),
                Guid.NewGuid()),
        };

        ScopedSnapshotCoherenceAssessment assessment = ScopedSnapshotCoherenceClassifier.Classify(
            scope,
            window,
            sourceConsistencyGuaranteed: false,
            [foreign]);

        assessment.Band.Should().Be(ScopedSnapshotCoherenceBand.Unknown);
        assessment.Reason.Should().Be(ScopedSnapshotCoherenceReasons.InvalidContributors);
    }

    private static AzureInventorySnapshotRecord Header(
        bool missingCapturedUtc = false,
        int? durationMs = null,
        string? captureVersion = null)
    {
        Guid tenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        Guid workspaceId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        Guid projectId = Guid.Parse("33333333-3333-3333-3333-333333333333");
        Guid snapshotId = Guid.Parse("44444444-4444-4444-4444-444444444444");

        return new AzureInventorySnapshotRecord
        {
            SnapshotId = snapshotId,
            TenantId = tenantId,
            WorkspaceId = workspaceId,
            ProjectId = projectId,
            PackageId = Guid.NewGuid(),
            CapturedUtc = missingCapturedUtc ? null : Captured.UtcDateTime,
            CaptureStatus = AzureInventoryCaptureStatus.Succeeded,
            UpdatedUtc = Captured.AddMinutes(1).UtcDateTime,
            DurationMs = durationMs,
            CaptureVersion = captureVersion,
        };
    }

    private static AzureInventoryResourceRecord Resource() => new()
    {
        ResourceRowId = Guid.NewGuid(),
        SnapshotId = Guid.Parse("44444444-4444-4444-4444-444444444444"),
        TenantId = Guid.Parse("11111111-1111-1111-1111-111111111111"),
        CloudResourceId = Guid.Parse("55555555-5555-5555-5555-555555555555"),
        AzureResourceId = "/subscriptions/sub/resourceGroups/rg/providers/Microsoft.Storage/storageAccounts/sa",
        ResourceType = "Microsoft.Storage/storageAccounts",
        SourceEvidenceReference = "resources.json",
    };
}