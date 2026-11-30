using ArchLucid.Application.Architecture;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Drafts;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;

using Moq;

namespace ArchLucid.Application.Tests.Architecture;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class ArchitectureIdentityBackfillProgressTests
{
    private const int PageSize = 500;
    private static readonly ScopeContext Scope = new()
    {
        TenantId = Guid.NewGuid(),
        WorkspaceId = Guid.NewGuid(),
        ProjectId = Guid.NewGuid(),
    };

    [Fact]
    public async Task Backfill_hands_full_unspawned_draft_page_to_orphan_phase()
    {
        Mock<IArchitectureIdentityService> identities = new();
        Mock<IDraftRequestRepository> drafts = new();
        List<DraftRequestResponse> pending = Enumerable.Range(0, PageSize)
            .Select(i => new DraftRequestResponse { DraftId = Guid.NewGuid(), CreatedUtc = DateTime.UnixEpoch.AddSeconds(i), Document = new() })
            .ToList();
        int reads = 0;
        drafts.Setup(repository => repository.ListWithNullArchitectureIdAsync(
                Scope.TenantId, Scope.WorkspaceId, Scope.ProjectId, PageSize, It.IsAny<(DateTime, Guid)?>(), CancellationToken.None))
            .ReturnsAsync(() => ReadBoundedPage(pending, ref reads));
        identities.Setup(service => service.EnsureForDraftAsync(
                Scope, It.IsAny<Guid>(), It.IsAny<string>(), CancellationToken.None))
            .ReturnsAsync((ScopeContext scope, Guid draftId, string title, CancellationToken ct) =>
            {
                pending.RemoveAll(draft => draft.DraftId == draftId);
                return new ArchitectureIdentityRecord { ArchitectureId = Guid.NewGuid() };
            });
        Mock<IRunRepository> runs = new();
        runs.Setup(repository => repository.ListWithNullArchitectureIdAsync(Scope, PageSize, It.IsAny<(DateTime, Guid)?>(), CancellationToken.None))
            .ReturnsAsync(Array.Empty<RunRecord>());

        ArchitectureIdentityBackfillReport report = await Create(identities, drafts, runs).BackfillScopeAsync(Scope);

        Assert.Equal(0, report.SpawnedDraftsLinked);
        Assert.Equal(PageSize, report.OrphanDraftsLinked);
        Assert.Equal(3, reads);
    }

    [Fact]
    public async Task Backfill_stops_both_run_phases_when_a_full_page_cannot_be_linked()
    {
        Mock<IArchitectureIdentityService> identities = new();
        Mock<IRunRepository> runs = new();
        List<RunRecord> pending = Enumerable.Range(0, PageSize)
            .Select(_ => new RunRecord { RunId = Guid.NewGuid(), PackageOrigin = ArchitecturePackageOrigin.Reviewed })
            .ToList();
        int reads = 0;
        runs.Setup(repository => repository.ListWithNullArchitectureIdAsync(Scope, PageSize, It.IsAny<(DateTime, Guid)?>(), CancellationToken.None))
            .ReturnsAsync(() => ReadBoundedPage(pending, ref reads));

        ArchitectureIdentityBackfillReport report = await Create(identities, EmptyDrafts(), runs).BackfillScopeAsync(Scope);

        Assert.Equal(0, report.TotalMutations);
        Assert.Equal(2, reads);
    }

    [Fact]
    public async Task Backfill_keeps_reading_after_a_full_page_makes_progress()
    {
        Mock<IArchitectureIdentityService> identities = new();
        Mock<IRunRepository> runs = new();
        List<RunRecord> pending = Enumerable.Range(0, PageSize + 1)
            .Select(i => new RunRecord { RunId = Guid.NewGuid(), CreatedUtc = DateTime.UnixEpoch.AddSeconds(i), PackageOrigin = ArchitecturePackageOrigin.Created })
            .ToList();
        int reads = 0;
        runs.Setup(repository => repository.ListWithNullArchitectureIdAsync(Scope, PageSize, It.IsAny<(DateTime, Guid)?>(), CancellationToken.None))
            .ReturnsAsync(() => ReadBoundedPage(pending, ref reads));
        identities.Setup(service => service.EnsureCreatedRunIdentityAsync(
                Scope, It.IsAny<Guid>(), It.IsAny<string?>(), CancellationToken.None))
            .ReturnsAsync((ScopeContext scope, Guid runId, string? modelId, CancellationToken ct) =>
            {
                pending.RemoveAll(run => run.RunId == runId);
                return new ArchitectureIdentityRecord { ArchitectureId = Guid.NewGuid() };
            });

        ArchitectureIdentityBackfillReport report = await Create(identities, EmptyDrafts(), runs).BackfillScopeAsync(Scope);

        Assert.Equal(PageSize + 1, report.CreatedRunsLinked);
        Assert.Empty(pending);
        runs.Verify(repository => repository.ListWithNullArchitectureIdAsync(
            Scope, PageSize, It.Is<(DateTime, Guid)?>(cursor =>
                cursor.HasValue && cursor.Value.Item1 == DateTime.UnixEpoch.AddSeconds(PageSize - 1)),
            CancellationToken.None), Times.Once);
        Assert.Equal(3, reads);
    }

    private static IReadOnlyList<T> ReadBoundedPage<T>(List<T> pending, ref int reads)
    {
        // Fail deterministically on a repeated page instead of hanging the test.
        if (++reads > 3)
            throw new InvalidOperationException("The backfill kept rereading an unchanged page.");

        return pending.Take(PageSize).ToArray();
    }

    private static Mock<IDraftRequestRepository> EmptyDrafts()
    {
        Mock<IDraftRequestRepository> drafts = new();
        drafts.Setup(repository => repository.ListWithNullArchitectureIdAsync(
                Scope.TenantId, Scope.WorkspaceId, Scope.ProjectId, PageSize, It.IsAny<(DateTime, Guid)?>(), CancellationToken.None))
            .ReturnsAsync(Array.Empty<DraftRequestResponse>());
        return drafts;
    }

    private static ArchitectureIdentityBackfillService Create(
        Mock<IArchitectureIdentityService> identities,
        Mock<IDraftRequestRepository> drafts,
        Mock<IRunRepository> runs) => new(identities.Object, Mock.Of<IArchitectureIdentityRepository>(),
            runs.Object, drafts.Object, Mock.Of<IArchitectureRequestRepository>());
}
