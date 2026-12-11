using ArchLucid.Application.Audit;
using ArchLucid.Application.Runs;
using ArchLucid.Contracts.Runs;
using ArchLucid.Core.Persistence.ApplicationPorts.Runs;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;

using FluentAssertions;

using Moq;

namespace ArchLucid.Application.Tests.Runs;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class RunDetailTimelinesBundleReadServiceTests
{
    private static readonly ScopeContext Scope = new()
    {
        TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
        WorkspaceId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
        ProjectId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc"),
    };

    private static readonly Guid RunId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");

    [Fact]
    public async Task TryBuildAsync_returns_null_when_pipeline_timeline_missing()
    {
        Mock<IRunPipelineAuditTimelineService> timeline = new(MockBehavior.Strict);
        timeline.Setup(t => t.GetTimelineAsync(Scope, RunId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyList<RunPipelineTimelineItemDto>?)null);

        Mock<IRunRepository> runs = new(MockBehavior.Strict);
        Mock<IRunStageOutcomesRepository> stages = new(MockBehavior.Strict);
        stages.Setup(s => s.ListByRunIdAsync(RunId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<StageTimelineSummary>());
        runs.Setup(r => r.GetByIdAsync(Scope, RunId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RunRecord { RunId = RunId });

        RunDetailTimelinesBundleReadService sut = new(timeline.Object, runs.Object, stages.Object);

        RunDetailTimelinesBundleReadModel? result =
            await sut.TryBuildAsync(Scope, RunId, CancellationToken.None);

        result.Should().BeNull();
    }
}