using ArchLucid.Application.Architecture;
using ArchLucid.Contracts.Agents;
using ArchLucid.Core.AgentEvaluation;
using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Persistence.DecisionTraces;
using ArchLucid.Contracts.Metadata;
using ArchLucid.Core.Configuration;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace ArchLucid.Application.Tests.Architecture;

[Trait("Suite", "Application")]
[Trait("Category", "Unit")]
public sealed class RunRoiEstimatorTests
{
    [SkippableFact]
    public void Estimate_sums_inputs_with_configured_multipliers()
    {
        RunRoiEstimatorOptions opts = new()
        {
            HoursPerCriticalFinding = 8,
            HoursPerErrorFinding = 4,
            HoursPerWarningFinding = 2,
            HoursPerInfoFinding = 1,
            HoursPerManifestModeledElement = 1,
            HoursPerDecisionTrace = 1,
            HoursPerCompletedAgentResult = 1
        };

        IRunRoiEstimator sut = new RunRoiEstimator(Options.Create(opts), TimeProvider.System);

        ArchitectureRunDetail detail = new()
        {
            Run = new ArchitectureRun { RunId = Guid.NewGuid().ToString("N"), RequestId = "req" },
            Results =
            [
                new AgentResult
                {
                    ResultId = "a",
                    TaskId = "t1",
                    RunId = "r",
                    AgentType = AgentType.Topology,
                    Findings =
                    [
                        new ArchitectureFinding { FindingId = "f1", Severity = FindingSeverity.Critical },
                        new ArchitectureFinding { FindingId = "f2", Severity = FindingSeverity.Warning }
                    ]
                },
                new AgentResult { ResultId = "b", TaskId = "t2", RunId = "r", AgentType = AgentType.Cost }
            ],
            Manifest = null,
            DecisionTraces =
            [
                RunEventTraceDto.From(new RunEventTracePayload { RunId = "r", EventType = "a" }),
                RunEventTraceDto.From(new RunEventTracePayload { RunId = "r", EventType = "b" })
            ]
        };

        RunRoiScorecardDto r = sut.Estimate(detail);

        Assert.Equal(2, r.AgentFindingTotalCount);
        Assert.Equal(2, r.CompletedAgentResultCount);
        Assert.Equal(0, r.ManifestModeledElementApproxCount);
        Assert.Equal(2, r.DecisionTraceCount);
        // 1 Critical (8) + 1 Warning (2) + 2 Agent Results (2) + 2 Decision Traces (2) = 14
        Assert.Equal(14, r.EstimatedManualHoursSaved);
        Assert.Equal(detail.Run.RunId, r.RunId);
    }

    [Fact]
    public void Estimate_uses_configured_utc_clock()
    {
        DateTimeOffset now = new(2026, 10, 22, 16, 30, 0, TimeSpan.FromHours(2));
        using ServiceProvider services = new ServiceCollection()
            .AddSingleton<TimeProvider>(new FixedTimeProvider(now))
            .AddSingleton(Options.Create(new RunRoiEstimatorOptions()))
            .AddTransient<IRunRoiEstimator, RunRoiEstimator>()
            .BuildServiceProvider();
        IRunRoiEstimator estimator = services.GetRequiredService<IRunRoiEstimator>();

        RunRoiScorecardDto result = estimator.Estimate(new ArchitectureRunDetail());

        Assert.Equal(now.UtcDateTime, result.EstimatedUtc);
        Assert.Equal(DateTimeKind.Utc, result.EstimatedUtc.Kind);
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now.ToUniversalTime();
    }
}
