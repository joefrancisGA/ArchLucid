using ArchLucid.Application.Determinism;
using ArchLucid.Application.Diffs;
using ArchLucid.Contracts.Agents;
using ArchLucid.Core.AgentEvaluation;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Manifest;

using FluentAssertions;

using Moq;

namespace ArchLucid.Application.Tests;

/// <summary>
/// <see cref="DeterminismCheckService"/> unit tests (validation, drift aggregation).
/// </summary>
[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class DeterminismCheckServiceTests
{
    [SkippableFact]
    public async Task RunAsync_iterations_below_two_throws()
    {
        Mock<IReplayRunService> replay = new();
        Mock<IAgentResultDiffService> agentDiff = new();
        Mock<IManifestDiffService> manifestDiff = new();

        DeterminismCheckService sut = new(replay.Object, agentDiff.Object, manifestDiff.Object);

        DeterminismCheckRequest request = new() { RunId = "r1", Iterations = 1 };

        Func<Task> act = async () => await sut.RunAsync(request, CancellationToken.None);

        await act.Should().ThrowAsync<ArgumentOutOfRangeException>();
    }

    [SkippableFact]
    public async Task RunAsync_when_replays_match_marks_deterministic()
    {
        GoldenManifest matchingManifest = new() { RunId = "src", SystemName = "Sys" };
        List<AgentResult> results =
        [
            new()
            {
                RunId = "any",
                TaskId = "t1",
                AgentType = AgentType.Topology,
                Confidence = 0.5,
                ResultId = "res",
                CreatedUtc = TimeProvider.System.UtcNowDateTime(),
            },
        ];

        ReplayRunResult baseline = new()
        {
            OriginalRunId = "src",
            ReplayRunId = "base",
            ExecutionMode = ExecutionModes.Current,
            Results = results,
            Manifest = matchingManifest,
        };

        ReplayRunResult iteration1 = new()
        {
            OriginalRunId = "src",
            ReplayRunId = "iter1",
            ExecutionMode = ExecutionModes.Current,
            Results = results,
            Manifest = matchingManifest,
        };

        ReplayRunResult iteration2 = new()
        {
            OriginalRunId = "src",
            ReplayRunId = "iter2",
            ExecutionMode = ExecutionModes.Current,
            Results = results,
            Manifest = matchingManifest,
        };

        int replayCall = 0;
        Mock<IReplayRunService> replay = new();
        replay.Setup(x => x.ReplayAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<bool>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                replayCall++;
                ReplayRunResult next = replayCall switch
                {
                    1 => baseline,
                    2 => iteration1,
                    3 => iteration2,
                    _ => throw new InvalidOperationException($"Unexpected ReplayAsync call #{replayCall}."),
                };

                return Task.FromResult(next);
            });

        Mock<IAgentResultDiffService> agentDiff = new();
        agentDiff
            .Setup(x => x.Compare(
                It.IsAny<string>(),
                It.IsAny<IReadOnlyCollection<AgentResult>>(),
                It.IsAny<string>(),
                It.IsAny<IReadOnlyCollection<AgentResult>>()))
            .Returns(
                new AgentResultDiffResult { LeftRunId = "base", RightRunId = "iter1", AgentDeltas = [], });

        Mock<IManifestDiffService> manifestDiff = new();
        manifestDiff
            .Setup(x => x.Compare(matchingManifest, matchingManifest))
            .Returns(new ManifestDiffResult());

        DeterminismCheckService sut = new(replay.Object, agentDiff.Object, manifestDiff.Object);

        DeterminismCheckResult output = await sut.RunAsync(
            new DeterminismCheckRequest
            {
                RunId = "src", Iterations = 2, ExecutionMode = ExecutionModes.Current, CommitReplays = false,
            },
            CancellationToken.None);

        output.IsDeterministic.Should().BeTrue();
        output.BaselineReplayRunId.Should().Be("base");
        output.IterationResults.Should().HaveCount(2);
        output.IterationResults.Should().OnlyContain(x => x.MatchesBaselineAgentResults && x.MatchesBaselineManifest);
        output.Warnings.Should().BeEmpty();
    }

    [SkippableFact]
    public async Task RunAsync_when_agent_diff_reports_drift_marks_non_deterministic_and_warns()
    {
        List<AgentResult> baselineResults =
        [
            new()
            {
                RunId = "b",
                TaskId = "t1",
                AgentType = AgentType.Topology,
                Confidence = 0.5,
                ResultId = "res",
                CreatedUtc = TimeProvider.System.UtcNowDateTime(),
            },
        ];

        List<AgentResult> driftResults =
        [
            new()
            {
                RunId = "i",
                TaskId = "t1",
                AgentType = AgentType.Topology,
                Confidence = 0.9,
                ResultId = "res",
                CreatedUtc = TimeProvider.System.UtcNowDateTime(),
            },
        ];

        ReplayRunResult baseline = new()
        {
            OriginalRunId = "src", ReplayRunId = "base", ExecutionMode = ExecutionModes.Current, Results = baselineResults,
        };

        ReplayRunResult iteration1 = new()
        {
            OriginalRunId = "src", ReplayRunId = "iter1", ExecutionMode = ExecutionModes.Current, Results = driftResults,
        };

        ReplayRunResult iteration2 = new()
        {
            OriginalRunId = "src", ReplayRunId = "iter2", ExecutionMode = ExecutionModes.Current, Results = driftResults,
        };

        int replayCall = 0;
        Mock<IReplayRunService> replay = new();
        replay.Setup(x => x.ReplayAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<bool>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                replayCall++;
                ReplayRunResult next = replayCall switch
                {
                    1 => baseline,
                    2 => iteration1,
                    3 => iteration2,
                    _ => throw new InvalidOperationException($"Unexpected ReplayAsync call #{replayCall}."),
                };

                return Task.FromResult(next);
            });

        Mock<IAgentResultDiffService> agentDiff = new();
        agentDiff
            .Setup(x => x.Compare(
                It.IsAny<string>(),
                It.IsAny<IReadOnlyCollection<AgentResult>>(),
                It.IsAny<string>(),
                It.IsAny<IReadOnlyCollection<AgentResult>>()))
            .Returns(
                new AgentResultDiffResult
                {
                    AgentDeltas =
                    [
                        new AgentResultDelta { AgentType = AgentType.Topology, AddedClaims = ["new-claim"], },
                    ],
                });

        Mock<IManifestDiffService> manifestDiff = new();

        DeterminismCheckService sut = new(replay.Object, agentDiff.Object, manifestDiff.Object);

        DeterminismCheckResult output = await sut.RunAsync(
            new DeterminismCheckRequest { RunId = "src", Iterations = 2, ExecutionMode = ExecutionModes.Current },
            CancellationToken.None);

        output.IsDeterministic.Should().BeFalse();
        output.Warnings.Should().ContainSingle().Which.Should().Contain("Determinism check detected replay drift.");
        output.IterationResults[0].MatchesBaselineAgentResults.Should().BeFalse();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RunAsync_distinguishes_missing_manifests_from_asymmetric_replay_output(bool replayStoresManifest)
    {
        ReplayRunResult baseline = new()
        {
            OriginalRunId = "src", ReplayRunId = "base", ExecutionMode = ExecutionModes.Current, Results = [],
        };
        ReplayRunResult comparison = new()
        {
            OriginalRunId = "src", ReplayRunId = "comparison", ExecutionMode = ExecutionModes.Current, Results = [],
            Manifest = replayStoresManifest ? new GoldenManifest { RunId = "comparison", SystemName = "Sys" } : null,
        };
        Mock<IReplayRunService> replay = new();
        replay.SetupSequence(x => x.ReplayAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(baseline)
            .ReturnsAsync(comparison)
            .ReturnsAsync(comparison);

        Mock<IAgentResultDiffService> agentDiff = new();
        agentDiff.Setup(x => x.Compare(
                It.IsAny<string>(), It.IsAny<IReadOnlyCollection<AgentResult>>(),
                It.IsAny<string>(), It.IsAny<IReadOnlyCollection<AgentResult>>()))
            .Returns(new AgentResultDiffResult());

        Mock<IManifestDiffService> manifestDiff = new(MockBehavior.Strict);
        DeterminismCheckService sut = new(replay.Object, agentDiff.Object, manifestDiff.Object);
        DeterminismCheckResult result = await sut.RunAsync(
            new DeterminismCheckRequest { RunId = "src", Iterations = 2, ExecutionMode = ExecutionModes.Current },
            CancellationToken.None);

        result.IsDeterministic.Should().BeFalse();
        result.Warnings.Should().ContainSingle().Which.Should().StartWith(replayStoresManifest
            ? "Determinism check detected replay drift."
            : "Determinism could not be established");
        result.IterationResults.Should().OnlyContain(iteration =>
            iteration.MatchesBaselineAgentResults && !iteration.MatchesBaselineManifest);
        manifestDiff.VerifyNoOtherCalls();
    }

    [SkippableFact]
    public async Task RunAsync_when_manifest_diff_has_warnings_only_marks_manifest_drift()
    {
        GoldenManifest baselineManifest = new() { RunId = "base", SystemName = "Sys" };
        GoldenManifest iterationManifest = new() { RunId = "iter1", SystemName = "Sys" };
        List<AgentResult> results =
        [
            new()
            {
                RunId = "any",
                TaskId = "t1",
                AgentType = AgentType.Topology,
                Confidence = 0.5,
                ResultId = "res",
                CreatedUtc = TimeProvider.System.UtcNowDateTime(),
            },
        ];

        ReplayRunResult baseline = new()
        {
            OriginalRunId = "src",
            ReplayRunId = "base",
            ExecutionMode = ExecutionModes.Current,
            Results = results,
            Manifest = baselineManifest,
        };

        ReplayRunResult iteration1 = new()
        {
            OriginalRunId = "src",
            ReplayRunId = "iter1",
            ExecutionMode = ExecutionModes.Current,
            Results = results,
            Manifest = iterationManifest,
        };

        ReplayRunResult iteration2 = new()
        {
            OriginalRunId = "src",
            ReplayRunId = "iter2",
            ExecutionMode = ExecutionModes.Current,
            Results = results,
            Manifest = iterationManifest,
        };

        int replayCall = 0;
        Mock<IReplayRunService> replay = new();
        replay.Setup(x => x.ReplayAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<bool>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                replayCall++;
                ReplayRunResult next = replayCall switch
                {
                    1 => baseline,
                    2 => iteration1,
                    3 => iteration2,
                    _ => throw new InvalidOperationException($"Unexpected ReplayAsync call #{replayCall}."),
                };

                return Task.FromResult(next);
            });

        Mock<IAgentResultDiffService> agentDiff = new();
        agentDiff
            .Setup(x => x.Compare(
                It.IsAny<string>(),
                It.IsAny<IReadOnlyCollection<AgentResult>>(),
                It.IsAny<string>(),
                It.IsAny<IReadOnlyCollection<AgentResult>>()))
            .Returns(new AgentResultDiffResult { AgentDeltas = [] });

        ManifestDiffResult warningsOnlyDiff = new()
        {
            Warnings = ["SystemName differs between compared manifests."],
        };

        Mock<IManifestDiffService> manifestDiff = new();
        manifestDiff
            .Setup(x => x.Compare(baselineManifest, iterationManifest))
            .Returns(warningsOnlyDiff);

        DeterminismCheckService sut = new(replay.Object, agentDiff.Object, manifestDiff.Object);

        DeterminismCheckResult output = await sut.RunAsync(
            new DeterminismCheckRequest { RunId = "src", Iterations = 2, ExecutionMode = ExecutionModes.Current },
            CancellationToken.None);

        output.IsDeterministic.Should().BeFalse();
        output.IterationResults.Should().OnlyContain(iteration => !iteration.MatchesBaselineManifest);
        output.IterationResults.Should().OnlyContain(iteration => iteration.ManifestDriftWarnings.Count == 1);
    }
}
