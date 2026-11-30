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

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace ArchLucid.AgentRuntime.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class RealAgentExecutorIdempotencyTests
{
    [SkippableFact]
    public async Task ExecuteAsync_when_persisted_successful_result_exists_skips_handler_for_that_task()
    {
        CountingStubHandler topology = new(AgentType.Topology);
        CountingStubHandler compliance = new(AgentType.Compliance);
        InMemoryAgentResultRepository resultRepository = new(new InMemoryAgentResultEnrichmentRepository());
        string runId = Guid.NewGuid().ToString("N");

        AgentResult persistedTopology = new()
        {
            ResultId = "res-topo",
            TaskId = "task-topo",
            RunId = runId,
            AgentType = AgentType.Topology,
            Confidence = 0.9,
            Claims = ["already done"],
            EvidenceRefs = [],
            Findings = [],
        };

        await resultRepository.CreateAsync(persistedTopology, CancellationToken.None);

        RealAgentExecutor sut = CreateSut(resultRepository, topology, compliance);
        ArchitectureRequest request = MinimalRequest();
        AgentEvidencePackage evidence = new();
        AgentTask taskTopology = new() { TaskId = "task-topo", RunId = runId, AgentType = AgentType.Topology };
        AgentTask taskCompliance = new() { TaskId = "task-comp", RunId = runId, AgentType = AgentType.Compliance };

        IReadOnlyList<AgentResult> results = await sut.ExecuteAsync(
            runId,
            request,
            evidence,
            [taskTopology, taskCompliance],
            CancellationToken.None);

        topology.InvocationCount.Should().Be(0);
        compliance.InvocationCount.Should().Be(1);
        results.Should().HaveCount(2);
        results.Single(r => r.TaskId == "task-topo").Claims.Should().Contain("already done");
        results.Single(r => r.TaskId == "task-comp").Claims.Should().Contain("stub");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ExecuteAsync_does_not_restamp_a_reused_critic_after_upstream_executes(bool hasStoredStamp)
    {
        CountingStubHandler topology = new(AgentType.Topology);
        CountingStubHandler cost = new(AgentType.Cost);
        CountingStubHandler compliance = new(AgentType.Compliance);
        CountingStubHandler critic = new(AgentType.Critic);
        InMemoryAgentResultRepository repository = new(new InMemoryAgentResultEnrichmentRepository());
        string runId = Guid.NewGuid().ToString("N");
        AgentResult persisted = new()
        {
            ResultId = "critic-v1",
            TaskId = "task-critic",
            RunId = runId,
            AgentType = AgentType.Critic,
            Claims = ["already done"],
            CreatedUtc = DateTime.UnixEpoch,
            UpstreamResultFingerprints = hasStoredStamp
                ? new Dictionary<string, string>(StringComparer.Ordinal) { [AgentType.Topology.ToString()] = "topology-v1" }
                : null,
        };
        await repository.CreateAsync(persisted, CancellationToken.None);

        RealAgentExecutor sut = CreateSut(repository, topology, cost, compliance, critic);
        IReadOnlyList<AgentResult> results = await sut.ExecuteAsync(
            runId, MinimalRequest(), new AgentEvidencePackage(),
            [
                new AgentTask { TaskId = "task-topo", RunId = runId, AgentType = AgentType.Topology },
                new AgentTask { TaskId = "task-cost", RunId = runId, AgentType = AgentType.Cost },
                new AgentTask { TaskId = "task-comp", RunId = runId, AgentType = AgentType.Compliance },
                new AgentTask { TaskId = "task-critic", RunId = runId, AgentType = AgentType.Critic },
            ],
            CancellationToken.None);

        topology.InvocationCount.Should().Be(1);
        cost.InvocationCount.Should().Be(1);
        compliance.InvocationCount.Should().Be(1);
        critic.InvocationCount.Should().Be(0);
        AgentResult reused = results.Single(r => r.AgentType == AgentType.Critic);
        reused.ResultId.Should().Be(persisted.ResultId);
        if (hasStoredStamp)
            reused.UpstreamResultFingerprints![AgentType.Topology.ToString()].Should().Be("topology-v1");
        else
            reused.UpstreamResultFingerprints.Should().BeNull();
        AgentDownstreamConsistency.IsCriticStale(reused, results).Should().BeTrue();
    }

    [SkippableFact]
    public async Task ExecuteAsync_when_persisted_degraded_result_exists_reinvokes_handler()
    {
        CountingStubHandler topology = new(AgentType.Topology);
        InMemoryAgentResultRepository resultRepository = new(new InMemoryAgentResultEnrichmentRepository());
        string runId = Guid.NewGuid().ToString("N");

        AgentResult degraded = new()
        {
            ResultId = "res-degraded",
            TaskId = "task-topo",
            RunId = runId,
            AgentType = AgentType.Topology,
            Confidence = 0,
            Claims = ["degraded placeholder"],
            EvidenceRefs = [],
            Findings = [],
            DegradationReasonCode = AgentHandlerDegradationReasonCodes.CircuitOpen,
        };

        await resultRepository.CreateAsync(degraded, CancellationToken.None);

        RealAgentExecutor sut = CreateSut(resultRepository, topology);
        AgentTask taskTopology = new() { TaskId = "task-topo", RunId = runId, AgentType = AgentType.Topology };

        await sut.ExecuteAsync(runId, MinimalRequest(), new AgentEvidencePackage(), [taskTopology], CancellationToken.None);

        topology.InvocationCount.Should().Be(1);
    }

    private static RealAgentExecutor CreateSut(InMemoryAgentResultRepository resultRepository, params IAgentHandler[] handlers)
    {
        IOptions<AgentExecutionResilienceOptions> ro = Options.Create(
            new AgentExecutionResilienceOptions { MaxConcurrentHandlers = 0, PerHandlerTimeoutSeconds = 0 });

        return new RealAgentExecutor(
            handlers,
            NullLogger<RealAgentExecutor>.Instance,
            new StubPromptMonitor(new AgentPromptCatalogOptions()),
            new FixedScopeProvider(
                new ScopeContext
                {
                    TenantId = ScopeIds.DefaultTenant,
                    WorkspaceId = ScopeIds.DefaultWorkspace,
                    ProjectId = ScopeIds.DefaultProject
                }),
            new AgentHandlerConcurrencyGate(ro),
            ro,
            Options.Create(new StagedCriticAgentOptions()),
            Options.Create(new AgentOutputQualityGateOptions()),
            new NoOpPromptRedactor(),
            new FixedValueOptionsMonitor<ArchLucidLlmOptions>(new ArchLucidLlmOptions()),
            resultRepository,
            new NoOpAgentExecutionTraceRecorder(),
            TopologyAgentHandlerTestFactory.CreateEmptyLedgerRepository(),
            RealAgentExecutorTestHosting.DevelopmentEnvironment,
            RealAgentExecutorTestHosting.EmptyConfiguration,
            new FixedValueOptionsMonitor<AgentExecutionOptions>(new AgentExecutionOptions { Mode = "Real" }));
    }

    private static ArchitectureRequest MinimalRequest() =>
        new()
        {
            RequestId = "r1",
            Description = "1234567890ab",
            SystemName = "S",
            Environment = "prod"
        };

    private sealed class StubPromptMonitor(AgentPromptCatalogOptions value) : IOptionsMonitor<AgentPromptCatalogOptions>
    {
        public AgentPromptCatalogOptions CurrentValue { get; } = value;

        public AgentPromptCatalogOptions Get(string? name) => CurrentValue;

        public IDisposable? OnChange(Action<AgentPromptCatalogOptions, string?> listener) => null;
    }

    private sealed class FixedScopeProvider(ScopeContext scope) : IScopeContextProvider
    {
        public ScopeContext GetCurrentScope() => scope;
    }

    private sealed class CountingStubHandler(AgentType agentType) : IAgentHandler
    {
        public int InvocationCount { get; private set; }

        public AgentType AgentType => agentType;

        public string AgentTypeKey => AgentTypeKeys.FromEnum(agentType);

        public Task<AgentResult> ExecuteAsync(
            string runId,
            ArchitectureRequest request,
            AgentEvidencePackage evidence,
            AgentTask task,
            CancellationToken cancellationToken = default)
        {
            InvocationCount++;

            return Task.FromResult(new AgentResult
            {
                ResultId = Guid.NewGuid().ToString("N"),
                TaskId = task.TaskId,
                RunId = runId,
                AgentType = agentType,
                Confidence = 0.5,
                Claims = ["stub"],
                EvidenceRefs = [],
                Findings = [],
            });
        }
    }
}
