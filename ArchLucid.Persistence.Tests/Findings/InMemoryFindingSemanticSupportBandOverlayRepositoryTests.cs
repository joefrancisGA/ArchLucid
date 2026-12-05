using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Persistence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Findings;

using FluentAssertions;

namespace ArchLucid.Persistence.Tests.Findings;

[Trait("Category", "Unit")]
[Trait("Suite", "Persistence")]
public sealed class InMemoryFindingSemanticSupportBandOverlayRepositoryTests
{
    [Fact]
    public async Task Upsert_rejects_blank_scorer_version()
    {
        InMemoryFindingSemanticSupportBandOverlayRepository repository = new();
        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
        };

        FindingSemanticSupportBandOverlayRecord overlay = new()
        {
            FindingId = "finding-1",
            Band = FindingSemanticSupportBand.Supported,
            ScorerVersion = " ",
        };

        Func<Task> act = () => repository.UpsertAsync(Guid.NewGuid(), scope, overlay, CancellationToken.None);

        await act.Should().ThrowAsync<ArgumentException>()
            .WithParameterName("overlay.ScorerVersion");
    }

    [Fact]
    public async Task FreezeSnapshot_blocks_further_upserts()
    {
        InMemoryFindingSemanticSupportBandOverlayRepository repository = new();
        Guid snapshotId = Guid.NewGuid();
        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
        };

        FindingSemanticSupportBandOverlayRecord overlay = new()
        {
            FindingId = "finding-1",
            Band = FindingSemanticSupportBand.Unchecked,
            ScorerVersion = "as057-v1",
        };

        await repository.UpsertAsync(snapshotId, scope, overlay, CancellationToken.None);
        await repository.FreezeSnapshotAsync(snapshotId, scope, CancellationToken.None);

        FindingSemanticSupportBandOverlayRecord rescore = new()
        {
            FindingId = "finding-1",
            Band = FindingSemanticSupportBand.Supported,
            ScorerVersion = "as057-v1",
        };

        Func<Task> act = () => repository.UpsertAsync(snapshotId, scope, rescore, CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task Rescores_use_project_values_rather_than_context_instance()
    {
        InMemoryFindingSemanticSupportBandOverlayRepository repository = new();
        Guid snapshotId = Guid.NewGuid();
        ScopeContext firstRequest = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
        };
        ScopeContext secondRequest = new()
        {
            TenantId = firstRequest.TenantId,
            WorkspaceId = firstRequest.WorkspaceId,
            ProjectId = firstRequest.ProjectId,
        };

        await repository.UpsertAsync(snapshotId, firstRequest, Overlay("as057-v1"), CancellationToken.None);
        await repository.UpsertAsync(snapshotId, secondRequest, Overlay("as057-v2"), CancellationToken.None);
        await repository.UpsertAsync(snapshotId, firstRequest, Overlay("as057-v3"), CancellationToken.None);

        IReadOnlyDictionary<string, FindingSemanticSupportBandOverlayRecord> overlays =
            await repository.GetBySnapshotAsync(snapshotId, secondRequest, CancellationToken.None);
        overlays.Should().ContainSingle();
        overlays["finding-1"].ScorerVersion.Should().Be("as057-v3");
    }

    private static FindingSemanticSupportBandOverlayRecord Overlay(string scorerVersion) => new()
    {
        FindingId = "finding-1",
        Band = FindingSemanticSupportBand.Supported,
        ScorerVersion = scorerVersion,
    };
}
