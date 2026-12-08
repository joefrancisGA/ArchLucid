using System.Diagnostics;

using ArchLucid.Contracts.Abstractions.Agents;
using ArchLucid.Contracts.Agents;
using ArchLucid.Core.AgentEvaluation;
using ArchLucid.Contracts.Common;
using ArchLucid.Contracts.Requests;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Repositories;

using ArchLucid.AgentRuntime.Tests.Support;
using ArchLucid.AgentRuntime.Tests.TestSupport;

using FluentAssertions;
using FluentAssertions.Specialized;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Polly.Timeout;

namespace ArchLucid.AgentRuntime.Tests;

/// <summary>
///     Validates bulkhead (concurrency gate) and per-handler Polly timeout wiring on <see cref="RealAgentExecutor" />.
/// </summary>
[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class AgentExecutionResilienceTests
{
    private static ArchitectureRequest MinimalRequest()
    {
        return new ArchitectureRequest
        {
            RequestId = "r1", Description = "1234567890ab", SystemName = "S", Environment = "prod"
        };
    }

    [SkippableFact]
    public async Task Bulkhead_max_concurrency_one_serializes_slow_handlers()
    {
        ConcurrencyObservingSlowStubHandler.ResetObservation();

        IOptions<AgentExecutionResilienceOptions> ro = Options.Create(
            new AgentExecutionResilienceOptions { MaxConcurrentHandlers = 1, PerHandlerTimeoutSeconds = 0 });

        RealAgentExecutor sut = new(
            [
                new ConcurrencyObservingSlowStubHandler(AgentType.Topology, 120),
                new ConcurrencyObservingSlowStubHandler(AgentType.Compliance, 120)
            ],
            NullLogger<RealAgentExecutor>.Instance,
            new StubPromptMonitor(new AgentPromptCatalogOptions()),
            new FixedScopeProvider(),
            new AgentHandlerConcurrencyGate(ro),
            ro,
            Options.Create(new StagedCriticAgentOptions()),
            Options.Create(new AgentOutputQualityGateOptions()),
            new NoOpPromptRedactor(),
            new FixedValueOptionsMonitor<ArchLucidLlmOptions>(new ArchLucidLlmOptions()),
            new InMemoryAgentResultRepository(new InMemoryAgentResultEnrichmentRepository()),
            new NoOpAgentExecutionTraceRecorder(),
            TopologyAgentHandlerTestFactory.CreateEmptyLedgerRepository(),
            RealAgentExecutorTestHosting.DevelopmentEnvironment,
            RealAgentExecutorTestHosting.EmptyConfiguration,
            new FixedValueOptionsMonitor<AgentExecutionOptions>(new AgentExecutionOptions { Mode = "Real" }));

        ArchitectureRequest request = MinimalRequest();
        AgentEvidencePackage evidence = new();
        string runId = Guid.NewGuid().ToString("N");
        AgentTask taskTopology = new() { TaskId = "tz", RunId = runId, AgentType = AgentType.Topology };
        AgentTask taskCompliance = new() { TaskId = "tc", RunId = runId, AgentType = AgentType.Compliance };

        Stopwatch sw = Stopwatch.StartNew();

        await sut.ExecuteAsync(runId, request, evidence, [taskTopology, taskCompliance], CancellationToken.None);

        sw.Elapsed.Should().BeGreaterThan(TimeSpan.FromMilliseconds(200));
        ConcurrencyObservingSlowStubHandler.PeakConcurrentExecutions.Should().Be(1);
    }

    [SkippableFact]
    public async Task Bulkhead_unlimited_allows_parallel_slow_handlers()
    {
        ConcurrencyObservingSlowStubHandler.ResetObservation();

        IOptions<AgentExecutionResilienceOptions> ro = Options.Create(
            new AgentExecutionResilienceOptions { MaxConcurrentHandlers = 0, PerHandlerTimeoutSeconds = 0 });

        RealAgentExecutor sut = new(
            [
                new ConcurrencyObservingSlowStubHandler(AgentType.Topology, 150),
                new ConcurrencyObservingSlowStubHandler(AgentType.Compliance, 150)
            ],
            NullLogger<RealAgentExecutor>.Instance,
            new StubPromptMonitor(new AgentPromptCatalogOptions()),
            new FixedScopeProvider(),
            new AgentHandlerConcurrencyGate(ro),
            ro,
            Options.Create(new StagedCriticAgentOptions()),
            Options.Create(new AgentOutputQualityGateOptions()),
            new NoOpPromptRedactor(),
            new FixedValueOptionsMonitor<ArchLucidLlmOptions>(new ArchLucidLlmOptions()),
            new InMemoryAgentResultRepository(new InMemoryAgentResultEnrichmentRepository()),
            new NoOpAgentExecutionTraceRecorder(),
            TopologyAgentHandlerTestFactory.CreateEmptyLedgerRepository(),
            RealAgentExecutorTestHosting.DevelopmentEnvironment,
            RealAgentExecutorTestHosting.EmptyConfiguration,
            new FixedValueOptionsMonitor<AgentExecutionOptions>(new AgentExecutionOptions { Mode = "Real" }));

        ArchitectureRequest request = MinimalRequest();
        AgentEvidencePackage evidence = new();
        string runId = Guid.NewGuid().ToString("N");
        AgentTask taskTopology = new() { TaskId = "tz", RunId = runId, AgentType = AgentType.Topology };
        AgentTask taskCompliance = new() { TaskId = "tc", RunId = runId, AgentType = AgentType.Compliance };

        Stopwatch sw = Stopwatch.StartNew();

        await sut.ExecuteAsync(runId, request, evidence, [taskTopology, taskCompliance], CancellationToken.None);

        // Disabled bulkhead must admit both handlers concurrently (serial admission would peak at 1).
        ConcurrencyObservingSlowStubHandler.PeakConcurrentExecutions.Should().Be(2);
        sw.Elapsed.Should().BeLessThan(TimeSpan.FromMilliseconds(280));
    }

    [SkippableFact]
    public async Task Per_handler_timeout_returns_degraded_result_for_non_critic_when_enabled()
    {
        CapturingAgentExecutionTraceRecorder traceRecorder = new();

        IOptions<AgentExecutionResilienceOptions> ro = Options.Create(
            new AgentExecutionResilienceOptions
            {
                MaxConcurrentHandlers = 0,
                PerHandlerTimeoutSeconds = 1,
                NonCriticDegradedFallbackEnabled = true,
            });

        RealAgentExecutor sut = new(
            [new HangingHandler(AgentType.Topology)],
            NullLogger<RealAgentExecutor>.Instance,
            new StubPromptMonitor(new AgentPromptCatalogOptions()),
            new FixedScopeProvider(),
            new AgentHandlerConcurrencyGate(ro),
            ro,
            Options.Create(new StagedCriticAgentOptions()),
            Options.Create(new AgentOutputQualityGateOptions()),
            new NoOpPromptRedactor(),
            new FixedValueOptionsMonitor<ArchLucidLlmOptions>(new ArchLucidLlmOptions()),
            new InMemoryAgentResultRepository(new InMemoryAgentResultEnrichmentRepository()),
            traceRecorder,
            TopologyAgentHandlerTestFactory.CreateEmptyLedgerRepository(),
            RealAgentExecutorTestHosting.DevelopmentEnvironment,
            RealAgentExecutorTestHosting.EmptyConfiguration,
            new FixedValueOptionsMonitor<AgentExecutionOptions>(new AgentExecutionOptions { Mode = "Real" }));

        ArchitectureRequest request = MinimalRequest();
        AgentEvidencePackage evidence = new();
        string runId = Guid.NewGuid().ToString("N");
        AgentTask task = new() { TaskId = "t1", RunId = runId, AgentType = AgentType.Topology };

        IReadOnlyList<AgentResult> results =
            await sut.ExecuteAsync(runId, request, evidence, [task], CancellationToken.None);

        results.Should().ContainSingle();
        results[0].Confidence.Should().Be(0);
        results[0].Claims.Should().ContainSingle(c => c.Contains("degraded", StringComparison.OrdinalIgnoreCase));

        traceRecorder.CallCount.Should().Be(1);
        CapturingAgentExecutionTraceRecorder.CapturedTraceCall? call = traceRecorder.LastCall;
        call.Should().NotBeNull();
        call!.RunId.Should().Be(runId);
        call.TaskId.Should().Be("t1");
        call.AgentType.Should().Be(AgentType.Topology);
        call.ParseSucceeded.Should().BeFalse();
        call.FailureReasonCode.Should().Be(AgentHandlerDegradationReasonCodes.HandlerTimeout);
        call.ModelDeploymentName.Should().Be(AgentExecutionTraceModelMetadata.DegradedHandlerDeploymentName);
        call.SystemPrompt.Should().BeEmpty();
        call.UserPrompt.Should().BeEmpty();
    }

    [SkippableFact]
    public async Task Per_handler_timeout_aborts_hanging_handler_when_degraded_fallback_disabled()
    {
        IOptions<AgentExecutionResilienceOptions> ro = Options.Create(
            new AgentExecutionResilienceOptions
            {
                MaxConcurrentHandlers = 0,
                PerHandlerTimeoutSeconds = 1,
                NonCriticDegradedFallbackEnabled = false,
            });

        RealAgentExecutor sut = new(
            [new HangingHandler(AgentType.Topology)],
            NullLogger<RealAgentExecutor>.Instance,
            new StubPromptMonitor(new AgentPromptCatalogOptions()),
            new FixedScopeProvider(),
            new AgentHandlerConcurrencyGate(ro),
            ro,
            Options.Create(new StagedCriticAgentOptions()),
            Options.Create(new AgentOutputQualityGateOptions()),
            new NoOpPromptRedactor(),
            new FixedValueOptionsMonitor<ArchLucidLlmOptions>(new ArchLucidLlmOptions()),
            new InMemoryAgentResultRepository(new InMemoryAgentResultEnrichmentRepository()),
            new NoOpAgentExecutionTraceRecorder(),
            TopologyAgentHandlerTestFactory.CreateEmptyLedgerRepository(),
            RealAgentExecutorTestHosting.DevelopmentEnvironment,
            RealAgentExecutorTestHosting.EmptyConfiguration,
            new FixedValueOptionsMonitor<AgentExecutionOptions>(new AgentExecutionOptions { Mode = "Real" }));

        ArchitectureRequest request = MinimalRequest();
        AgentEvidencePackage evidence = new();
        string runId = Guid.NewGuid().ToString("N");
        AgentTask task = new() { TaskId = "t1", RunId = runId, AgentType = AgentType.Topology };

        Func<Task> act = async () =>
            await sut.ExecuteAsync(runId, request, evidence, [task], CancellationToken.None);

        ExceptionAssertions<AgentExecutionFailedException> thrown =
            await act.Should().ThrowAsync<AgentExecutionFailedException>();

        thrown.Which.RunId.Should().Be(runId);
        thrown.Which.TaskCorrelation.Should().Be("t1");
        thrown.Which.InnerException.Should().BeOfType<AgentHandlerExecutionException>();

        thrown.Which.InnerException!.InnerException.Should().BeOfType<TimeoutRejectedException>();
    }

    [SkippableFact]
    public async Task Per_handler_timeout_fails_closed_for_critic_even_when_degraded_fallback_enabled()
    {
        IOptions<AgentExecutionResilienceOptions> ro = Options.Create(
            new AgentExecutionResilienceOptions
            {
                MaxConcurrentHandlers = 0,
                PerHandlerTimeoutSeconds = 1,
                NonCriticDegradedFallbackEnabled = true,
            });

        RealAgentExecutor sut = new(
            [new HangingHandler(AgentType.Critic)],
            NullLogger<RealAgentExecutor>.Instance,
            new StubPromptMonitor(new AgentPromptCatalogOptions()),
            new FixedScopeProvider(),
            new AgentHandlerConcurrencyGate(ro),
            ro,
            Options.Create(new StagedCriticAgentOptions()),
            Options.Create(new AgentOutputQualityGateOptions()),
            new NoOpPromptRedactor(),
            new FixedValueOptionsMonitor<ArchLucidLlmOptions>(new ArchLucidLlmOptions()),
            new InMemoryAgentResultRepository(new InMemoryAgentResultEnrichmentRepository()),
            new NoOpAgentExecutionTraceRecorder(),
            TopologyAgentHandlerTestFactory.CreateEmptyLedgerRepository(),
            RealAgentExecutorTestHosting.DevelopmentEnvironment,
            RealAgentExecutorTestHosting.EmptyConfiguration,
            new FixedValueOptionsMonitor<AgentExecutionOptions>(new AgentExecutionOptions { Mode = "Real" }));

        ArchitectureRequest request = MinimalRequest();
        AgentEvidencePackage evidence = new();
        string runId = Guid.NewGuid().ToString("N");
        AgentTask task = new() { TaskId = "critic-1", RunId = runId, AgentType = AgentType.Critic };

        Func<Task> act = async () =>
            await sut.ExecuteAsync(runId, request, evidence, [task], CancellationToken.None);

        await act.Should().ThrowAsync<AgentExecutionFailedException>();
    }

    private sealed class StubPromptMonitor(AgentPromptCatalogOptions value) : IOptionsMonitor<AgentPromptCatalogOptions>
    {
        public AgentPromptCatalogOptions CurrentValue
        {
            get;
        } = value;

        public AgentPromptCatalogOptions Get(string? name)
        {
            return CurrentValue;
        }

        public IDisposable? OnChange(Action<AgentPromptCatalogOptions, string?> listener)
        {
            return null;
        }
    }

    private sealed class FixedScopeProvider : IScopeContextProvider
    {
        public ScopeContext GetCurrentScope()
        {
            return new ScopeContext
            {
                TenantId = ScopeIds.DefaultTenant,
                WorkspaceId = ScopeIds.DefaultWorkspace,
                ProjectId = ScopeIds.DefaultProject
            };
        }
    }

    private sealed class ConcurrencyObservingSlowStubHandler(AgentType agentType, int delayMs) : IAgentHandler
    {
        private static int _inFlight;
        private static int _peakInFlight;

        public static int PeakConcurrentExecutions => Volatile.Read(ref _peakInFlight);

        public static void ResetObservation()
        {
            Volatile.Write(ref _inFlight, 0);
            Volatile.Write(ref _peakInFlight, 0);
        }

        public AgentType AgentType => agentType;

        public string AgentTypeKey => AgentTypeKeys.FromEnum(agentType);

        public async Task<AgentResult> ExecuteAsync(
            string runId,
            ArchitectureRequest request,
            AgentEvidencePackage evidence,
            AgentTask task,
            CancellationToken cancellationToken = default)
        {
            int concurrent = Interlocked.Increment(ref _inFlight);

            UpdatePeak(concurrent);

            try
            {
                await Task.Delay(delayMs, cancellationToken);

                return new AgentResult
                {
                    RunId = runId,
                    TaskId = task.TaskId,
                    AgentType = agentType,
                    Claims = [],
                    EvidenceRefs = []
                };
            }
            finally
            {
                Interlocked.Decrement(ref _inFlight);
            }
        }

        private static void UpdatePeak(int concurrent)
        {
            int observedPeak;
            int priorPeak = Volatile.Read(ref _peakInFlight);

            do
            {
                if (concurrent <= priorPeak)
                    return;

                observedPeak = priorPeak;
            }
            while (Interlocked.CompareExchange(ref _peakInFlight, concurrent, observedPeak) != observedPeak);
        }
    }

    private sealed class HangingHandler(AgentType agentType) : IAgentHandler
    {
        public AgentType AgentType => agentType;

        public string AgentTypeKey => AgentTypeKeys.FromEnum(agentType);

        public async Task<AgentResult> ExecuteAsync(
            string runId,
            ArchitectureRequest request,
            AgentEvidencePackage evidence,
            AgentTask task,
            CancellationToken cancellationToken = default)
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);

            return new AgentResult();
        }
    }
}
