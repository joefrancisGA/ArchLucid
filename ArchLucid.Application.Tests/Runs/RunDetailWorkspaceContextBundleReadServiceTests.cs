using ArchLucid.Application.Runs;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Queries;

using FluentAssertions;

using Moq;

namespace ArchLucid.Application.Tests.Runs;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class RunDetailWorkspaceContextBundleReadServiceTests
{
    private static readonly ScopeContext Scope = new()
    {
        TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
        WorkspaceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
        ProjectId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
    };

    private static readonly Guid RunId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");

    [Fact]
    public async Task BuildAsync_returns_null_when_current_run_missing()
    {
        Mock<IAuthorityQueryService> query = new(MockBehavior.Strict);
        query.Setup(q => q.GetRunSummaryAsync(Scope, RunId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((RunSummaryDto?)null);

        Mock<IRunDetailWorkspacePriorCompareReadService> priorCompare = new(MockBehavior.Strict);
        Mock<IRunDetailPageBundleShareAccess> shareAccess = new(MockBehavior.Strict);

        RunDetailWorkspaceContextBundleReadService sut =
            new(query.Object, priorCompare.Object);

        RunDetailWorkspaceContextBundleReadModel? result =
            await sut.BuildAsync(Scope, RunId, shareAccess.Object, CancellationToken.None);

        result.Should().BeNull();
    }

    [Fact]
    public async Task BuildAsync_omits_architecture_runs_when_share_access_denies()
    {
        Guid restrictedArchitecture = Guid.NewGuid();
        Guid visibleArchitecture = Guid.NewGuid();
        Guid visibleRun = Guid.NewGuid();
        RunSummaryDto current = Summary(RunId);
        IReadOnlyList<RunSummaryDto> candidates =
        [
            current,
            Summary(Guid.NewGuid(), restrictedArchitecture),
            Summary(visibleRun, visibleArchitecture),
        ];

        Mock<IAuthorityQueryService> query = new(MockBehavior.Strict);
        query.Setup(q => q.GetRunSummaryAsync(Scope, RunId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(current);
        query.Setup(q => q.ListRunsByProjectAsync(Scope, "project", 60, It.IsAny<CancellationToken>()))
            .ReturnsAsync(candidates);
        query.Setup(q => q.GetPriorCommittedRunSummaryBeforeCurrentAsync(
                Scope, RunId, "project", current.CreatedUtc, It.IsAny<CancellationToken>()))
            .ReturnsAsync((RunSummaryDto?)null);

        Mock<IRunDetailPageBundleShareAccess> shareAccess = new(MockBehavior.Strict);
        shareAccess.Setup(a => a.CanReadArchitectureAsync(
                Scope, restrictedArchitecture, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        shareAccess.Setup(a => a.CanReadArchitectureAsync(
                Scope, visibleArchitecture, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        Mock<IRunDetailWorkspacePriorCompareReadService> priorCompare = new(MockBehavior.Strict);

        RunDetailWorkspaceContextBundleReadService sut =
            new(query.Object, priorCompare.Object);

        RunDetailWorkspaceContextBundleReadModel result =
            (await sut.BuildAsync(Scope, RunId, shareAccess.Object, CancellationToken.None))!;

        result.RecentProjectRuns.Select(x => x.RunId)
            .Should().Contain(RunId)
            .And.Contain(visibleRun)
            .And.HaveCount(2);
    }

    private static RunSummaryDto Summary(Guid id, Guid? architectureId = null) => new()
    {
        RunId = id,
        ArchitectureId = architectureId,
        ProjectId = "project",
        CreatedUtc = DateTime.UnixEpoch,
    };
}