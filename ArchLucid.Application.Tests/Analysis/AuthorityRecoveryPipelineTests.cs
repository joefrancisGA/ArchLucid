using System.Security.Cryptography;
using System.Text.Json;

using ArchLucid.Application.Analysis;
using ArchLucid.Application.Runs;
using ArchLucid.Application.Runs.Orchestration;
using ArchLucid.Application.Runs.Orchestration.Pipeline;
using ArchLucid.Application.Runs.Orchestration.Pipeline.Stages;
using ArchLucid.ContextIngestion.Models;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Persistence.Context;
using ArchLucid.Contracts.Persistence.DecisionTraces;
using ArchLucid.Contracts.Persistence.Graph;
using ArchLucid.Contracts.Persistence.Ports;
using ArchLucid.Contracts.Scoping;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Integration;
using ArchLucid.Core.Manifest;
using ArchLucid.Core.Persistence.ApplicationPorts.Runs;
using ArchLucid.Core.Persistence.Graph;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Decisioning.Analysis;
using ArchLucid.Decisioning.Services;
using ArchLucid.KnowledgeGraph;
using ArchLucid.Persistence.Models;
using ArchLucid.Persistence.Orchestration.AnalysisRecovery;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

using Moq;

namespace ArchLucid.Application.Tests.Analysis;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class AuthorityRecoveryPipelineTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Canceled_manual_delivery_does_not_claim_the_next_stage(bool allowIntakeReuse)
    {
        ScopeContext scope = CreateScope();
        RunRecord run = new() { RunId = Guid.NewGuid(), ContextSnapshotId = Guid.NewGuid() };
        FakeTimeProvider clock = new();
        Mock<IAnalysisRecoveryRepository> storage = new(MockBehavior.Strict);
        Mock<IArchLucidUnitOfWorkFactory> factory = new(MockBehavior.Strict);
        Mock<IContextSnapshotRepository> contexts = new(MockBehavior.Strict);
        AnalysisRecoveryStageKey intake = AuthorityRecoveryPipeline.Key(scope, run.RunId, "context_ingestion");

        if (allowIntakeReuse)
        {
            contexts.Setup(r => r.GetByIdAsync(scope.ToReadScope(), run.ContextSnapshotId.Value, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ContextSnapshot());
            storage.Setup(s => s.ClaimAsync(intake, It.IsAny<string>(), It.IsAny<Guid>(), 30, 3, It.IsAny<CancellationToken>()))
                .ReturnsAsync((AnalysisRecoveryStageKey _, string version, Guid _, int _, int _, CancellationToken _) =>
                    new AnalysisRecoveryClaim
                    {
                        State = "succeeded", InputVersion = version, ResultReference = run.ContextSnapshotId.Value.ToString("D")
                    });
        }

        AuthorityRecoveryPipeline sut = CreatePipeline(storage.Object, factory.Object, clock, contexts.Object);
        using AnalysisExecutionBudget budget = new(new AnalysisStageExecutionOptions(), clock, TimeSpan.FromMinutes(5),
            CancellationToken.None);
        AuthorityPipelineContext context = new()
        {
            Run = run, Scope = scope, Request = new ContextIngestionRequest(), ExecutionBudget = budget,
            UnitOfWork = Mock.Of<IArchLucidUnitOfWork>(), UsesDurableRecovery = true,
        };
        int checks = 0;

        await Assert.ThrowsAsync<AuthorityManualRetryStoppedException>(() => sut.ExecuteAsync(context,
            (_, _) => throw new InvalidOperationException("Canceled delivery must not produce a checkpoint."),
            (_, _) => throw new InvalidOperationException("Canceled delivery must not publish."),
            CancellationToken.None, validateManualRetry: (transaction, _) =>
            {
                Assert.Null(transaction);
                return ++checks == 1 && allowIntakeReuse
                    ? Task.CompletedTask
                    : Task.FromException(new AuthorityManualRetryStoppedException());
            }));

        Assert.Equal(allowIntakeReuse ? 2 : 1, checks);
        storage.Verify(s => s.ClaimAsync(intake, It.IsAny<string>(), It.IsAny<Guid>(), 30, 3, It.IsAny<CancellationToken>()),
            allowIntakeReuse ? Times.Once() : Times.Never());
        storage.VerifyNoOtherCalls();
        factory.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Missing_saved_output_cannot_be_regenerated_or_used_to_publish()
    {
        ScopeContext scope = CreateScope();
        RunRecord run = new() { RunId = Guid.NewGuid(), ContextSnapshotId = Guid.NewGuid() };
        FakeTimeProvider clock = new();
        Mock<IAnalysisRecoveryRepository> storage = new(MockBehavior.Strict);
        Mock<IArchLucidUnitOfWorkFactory> factory = new(MockBehavior.Strict);
        AnalysisRecoveryStageKey key = AuthorityRecoveryPipeline.Key(scope, run.RunId, "context_ingestion");
        storage.Setup(s => s.ClaimAsync(key, It.IsAny<string>(), It.IsAny<Guid>(), 30, 3, It.IsAny<CancellationToken>()))
            .ReturnsAsync((AnalysisRecoveryStageKey _, string version, Guid _, int _, int _, CancellationToken _) =>
                new AnalysisRecoveryClaim
                {
                    State = "succeeded", InputVersion = version, ResultReference = run.ContextSnapshotId.Value.ToString("D")
                });
        AuthorityRecoveryPipeline recovery = CreatePipeline(storage.Object, factory.Object, clock);
        using AnalysisExecutionBudget budget = new(new AnalysisStageExecutionOptions(), clock, TimeSpan.FromMinutes(5),
            CancellationToken.None);
        AuthorityPipelineContext context = new()
        {
            Run = run, Scope = scope, Request = new ContextIngestionRequest(), ExecutionBudget = budget,
            UnitOfWork = Mock.Of<IArchLucidUnitOfWork>(), UsesDurableRecovery = true
        };

        await Assert.ThrowsAsync<ConflictException>(() => recovery.ExecuteAsync(context,
            (_, _) => throw new InvalidOperationException("Reused stage must not regenerate."),
            (_, _) => throw new InvalidOperationException("Missing checkpoint output must not publish."),
            CancellationToken.None));
        factory.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Restart_preserves_recovered_findings_but_never_claims_publication_after_required_engine_failure()
    {
        ScopeContext scope = CreateScope();
        RunRecord run = new()
        {
            RunId = Guid.NewGuid(), ContextSnapshotId = Guid.NewGuid(),
            GraphSnapshotId = Guid.NewGuid(), FindingsSnapshotId = Guid.NewGuid(),
        };
        Finding retained = new() { FindingId = "verified-independent", Title = "Verified configuration observation" };
        FindingsSnapshot snapshot = new()
        {
            FindingsSnapshotId = run.FindingsSnapshotId.Value,
            RunId = run.RunId,
            GenerationStatus = FindingsSnapshotGenerationStatus.PartiallyComplete,
            Findings = [retained],
            EngineFailures = [new()
            {
                EngineType = "required-security-fixture", Category = "Security",
                ExceptionType = "FixtureFailure", ErrorMessage = "synthetic required evidence unavailable",
            }],
        };
        var storage = new Mock<IAnalysisRecoveryRepository>(MockBehavior.Strict);
        var transactions = new Mock<IArchLucidUnitOfWorkFactory>(MockBehavior.Strict);
        var contexts = new Mock<IContextSnapshotRepository>(MockBehavior.Strict);
        var graphs = new Mock<IGraphSnapshotRepository>(MockBehavior.Strict);
        var findings = new Mock<IFindingsSnapshotRepository>(MockBehavior.Strict);
        contexts.Setup(r => r.GetByIdAsync(scope.ToReadScope(), run.ContextSnapshotId.Value, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ContextSnapshot());
        graphs.Setup(r => r.GetByIdAsync(scope, run.GraphSnapshotId.Value, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GraphSnapshot());
        findings.Setup(r => r.GetByIdAsync(scope, run.FindingsSnapshotId.Value, It.IsAny<CancellationToken>()))
            .ReturnsAsync(snapshot);

        Stage("context_ingestion", run.ContextSnapshotId.Value);
        Stage("graph", run.GraphSnapshotId.Value);
        Stage("findings", run.FindingsSnapshotId.Value);

        FakeTimeProvider clock = new();
        var replacement = CreatePipeline(storage.Object, transactions.Object, clock, contexts.Object, graphs.Object, findings.Object);
        using AnalysisExecutionBudget budget = new(new AnalysisStageExecutionOptions(), clock, TimeSpan.FromMinutes(5),
            CancellationToken.None);
        AuthorityPipelineContext context = new()
        {
            Run = run, Scope = scope, Request = new ContextIngestionRequest(), ExecutionBudget = budget,
            UnitOfWork = Mock.Of<IArchLucidUnitOfWork>(), UsesDurableRecovery = true,
        };

        var rejection = await Assert.ThrowsAsync<AnalysisDependencyRejectionException>(() => replacement.ExecuteAsync(context,
            (_, _) => throw new InvalidOperationException("A hydrated checkpoint must not regenerate."),
            (_, _) => throw new InvalidOperationException("Incomplete required coverage must not publish."),
            CancellationToken.None));

        Assert.Equal("incomplete_findings", rejection.Reason);
        Assert.Same(snapshot, context.FindingsSnapshot);
        Assert.Same(retained, Assert.Single(snapshot.Findings));
        Assert.Null(run.GoldenManifestId);
        storage.Verify(s => s.ClaimAsync(AuthorityRecoveryPipeline.Key(scope, run.RunId, "seal_and_publish"),
            It.IsAny<string>(), It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
        transactions.VerifyNoOtherCalls();

        void Stage(string name, Guid output) =>
            storage.Setup(s => s.ClaimAsync(AuthorityRecoveryPipeline.Key(scope, run.RunId, name), It.IsAny<string>(),
                    It.IsAny<Guid>(), 30, 3, It.IsAny<CancellationToken>()))
                .ReturnsAsync((AnalysisRecoveryStageKey _, string version, Guid _, int _, int _, CancellationToken _) =>
                    new AnalysisRecoveryClaim { State = "succeeded", InputVersion = version, ResultReference = output.ToString("D") });
    }

    [Theory]
    [InlineData("off")]
    [InlineData("observe")]
    [InlineData("near_deadline")]
    public async Task Changed_policy_reuses_intake_and_publishes_the_same_findings_as_a_clean_run(string shadowMode)
    {
        ScopeContext scope = CreateScope();
        FakeTimeProvider clock = new();
        var priorPolicy = SHA256.HashData("policy-v1"u8);
        var nextPolicy = SHA256.HashData("policy-v2"u8);
        var fixedEvidence = SHA256.HashData("same-input-inventory"u8);
        Dictionary<AnalysisRecoveryStageKey, AnalysisRecoveryClaim> journal = [];
        Dictionary<Guid, byte[]> seals = [];
        Dictionary<Guid, ContextSnapshot> intakeOutputs = [];
        List<(Guid Run, string Stage)> executed = [];
        int commits = 0;
        var storage = new Mock<IAnalysisRecoveryRepository>(MockBehavior.Strict);
        storage.Setup(r => r.ReadAsync(It.IsAny<AnalysisRecoveryStageKey>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((AnalysisRecoveryStageKey key, CancellationToken _) => journal.GetValueOrDefault(key));
        storage.Setup(r => r.ClaimForAuthorityInputsAsync(It.IsAny<AnalysisRecoveryStageKey>(), It.IsAny<string>(),
                It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((AnalysisRecoveryStageKey key, string version, Guid owner, int _, int _, CancellationToken _) =>
            {
                var previous = journal.GetValueOrDefault(key);
                return previous is { State: "succeeded" } && previous.InputVersion == version
                    ? previous
                    : journal[key] = new AnalysisRecoveryClaim
                    {
                        State = "running", Owner = owner, InputVersion = version,
                        Fence = (previous?.Fence ?? 0) + 1, Attempts = (previous?.Attempts ?? 0) + 1,
                    };
            });
        storage.Setup(r => r.CompleteAsync(It.IsAny<AnalysisRecoveryStageKey>(), It.IsAny<Guid>(),
                It.IsAny<long>(), It.IsAny<string>(), It.IsAny<IArchLucidUnitOfWork>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((AnalysisRecoveryStageKey key, Guid owner, long fence, string result, IArchLucidUnitOfWork? _, CancellationToken _) =>
            {
                var active = journal[key];
                Assert.Equal(owner, active.Owner);
                Assert.Equal(fence, active.Fence);
                journal[key] = new AnalysisRecoveryClaim
                {
                    State = "succeeded", InputVersion = active.InputVersion, Fence = fence,
                    Attempts = active.Attempts, ResultReference = result,
                };
                return true;
            });
        storage.Setup(r => r.ReleaseAsync(It.IsAny<AnalysisRecoveryStageKey>(), It.IsAny<Guid>(),
                It.IsAny<long>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((AnalysisRecoveryStageKey key, Guid _, long _, bool _, CancellationToken _) => journal.Remove(key));
        storage.Setup(r => r.IsCurrentAsync(It.IsAny<AnalysisRecoveryStageKey>(), It.IsAny<string>(),
                It.IsAny<string>(), It.IsAny<IArchLucidUnitOfWork>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((AnalysisRecoveryStageKey key, string version, string result, IArchLucidUnitOfWork _, CancellationToken _) =>
                journal.TryGetValue(key, out var claim) && claim.State == "succeeded" &&
                claim.InputVersion == version && claim.ResultReference == result);

        var contexts = new Mock<IContextSnapshotRepository>();
        contexts.Setup(r => r.GetByIdAsync(scope.ToReadScope(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ReadScopeTriple _, Guid id, CancellationToken _) => intakeOutputs[id]);
        var transactions = new Mock<IArchLucidUnitOfWorkFactory>();
        var transaction = new Mock<IArchLucidUnitOfWork>();
        transaction.Setup(t => t.CommitAsync(It.IsAny<CancellationToken>())).Callback(() => commits++).Returns(Task.CompletedTask);
        transactions.Setup(f => f.CreateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(transaction.Object);
        var intake = new Mock<IAuthorityPipelineContextIngestionStage>();
        var graph = new Mock<IAuthorityPipelineGraphStage>();
        var findings = new Mock<IAuthorityPipelineFindingsStage>();
        var artifacts = new Mock<IAuthorityPipelineArtifactsStage>();
        var engine = new PolicyCoverageFindingEngine(new GraphCoverageAnalyzer());
        bool stopBeforePublish = false;
        intake.Setup(s => s.ExecuteAsync(It.IsAny<AuthorityPipelineContext>(), It.IsAny<CancellationToken>()))
            .Returns((AuthorityPipelineContext ctx, CancellationToken _) =>
            {
                executed.Add((ctx.Run.RunId, "context_ingestion"));
                ctx.Run.ContextSnapshotId = Guid.NewGuid();
                intakeOutputs.Add(ctx.Run.ContextSnapshotId.Value, ctx.ContextSnapshot = new ContextSnapshot());
                return Task.CompletedTask;
            });
        graph.Setup(s => s.ExecuteAsync(It.IsAny<AuthorityPipelineContext>(), It.IsAny<CancellationToken>()))
            .Returns((AuthorityPipelineContext ctx, CancellationToken _) =>
            {
                executed.Add((ctx.Run.RunId, "graph"));
                ctx.Run.GraphSnapshotId = Guid.NewGuid();
                ctx.GraphSnapshot = new GraphSnapshot
                {
                    Nodes =
                    [
                        new() { NodeId = "storage", Label = "storage", NodeType = GraphNodeTypes.TopologyResource },
                        new() { NodeId = "rule", Label = "rule", NodeType = GraphNodeTypes.PolicyControl },
                    ],
                    Edges = priorPolicy.SequenceEqual(ctx.Run.PinnedPolicyPackIdsHashSha256!)
                        ? [new() { FromNodeId = "rule", ToNodeId = "storage", EdgeType = GraphEdgeTypes.AppliesTo, Weight = 1 }]
                        : [],
                };
                return Task.CompletedTask;
            });
        findings.Setup(s => s.ExecuteAsync(It.IsAny<AuthorityPipelineContext>(), It.IsAny<CancellationToken>()))
            .Returns(async (AuthorityPipelineContext ctx, CancellationToken ct) =>
            {
                executed.Add((ctx.Run.RunId, "findings"));
                ctx.Run.FindingsSnapshotId = Guid.NewGuid();
                if (ctx.CaptureTopologyShadowInput)
                    ctx.TopologyShadowAnalysisContext = new()
                    {
                        RunId = ctx.Run.RunId,
                        ContextSnapshotId = ctx.Run.ContextSnapshotId!.Value,
                    };
                ctx.FindingsSnapshot = new FindingsSnapshot
                {
                    GenerationStatus = FindingsSnapshotGenerationStatus.Complete,
                    Findings = (await engine.AnalyzeAsync(ctx.GraphSnapshot!, null, ct)).ToList(),
                };
            });
        artifacts.Setup(s => s.ExecuteAsync(It.IsAny<AuthorityPipelineContext>(), It.IsAny<CancellationToken>()))
            .Returns((AuthorityPipelineContext ctx, CancellationToken _) =>
            {
                if (stopBeforePublish)
                    throw new InvalidOperationException("fixture interruption before sealing");
                ctx.Run.GoldenManifestId = Guid.NewGuid();
                ctx.Run.ArtifactBundleId = Guid.NewGuid();
                return Task.CompletedTask;
            });
        RunRecord publishedPrior = NewRun(priorPolicy);
        await RunAsync(publishedPrior);
        byte[] archived = seals[publishedPrior.RunId].ToArray();

        RunRecord resumed = NewRun(priorPolicy);
        stopBeforePublish = true;
        var interruption = await Assert.ThrowsAsync<InvalidOperationException>(() => RunAsync(resumed));
        Assert.Equal("fixture interruption before sealing", interruption.Message);
        Assert.DoesNotContain(resumed.RunId, seals.Keys);
        Guid intakeId = resumed.ContextSnapshotId!.Value;
        Guid oldFindingsId = resumed.FindingsSnapshotId!.Value;
        resumed.PinnedPolicyPackIdsHashSha256 = nextPolicy;
        stopBeforePublish = false;
        int shadowObservations = 0;
        int beforeRestart = commits;
        var shadowLogger = new ShadowEventLogger(() =>
        {
            Assert.Equal(beforeRestart + 2, commits);
            Assert.Equal("succeeded", journal[AuthorityRecoveryPipeline.Key(scope, resumed.RunId, "findings")].State);
            Assert.DoesNotContain(resumed.RunId, seals.Keys);
            shadowObservations++;
        });
        var shadowSettings = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            [AuthorityTopologyRuntimeShadow.RunIdKey] = shadowMode == "off" ? null : resumed.RunId.ToString("D"),
        }).Build();
        var scopeProvider = new Mock<IScopeContextProvider>(MockBehavior.Strict);
        scopeProvider.Setup(x => x.GetCurrentScope()).Returns(scope);
        var observer = new AuthorityTopologyRuntimeShadow(shadowSettings, new Mock<IEffectiveGovernanceLoader>(MockBehavior.Strict).Object,
            Options.Create(new RoiCostEvidenceFreshnessOptions()), clock, shadowLogger, scopeProvider.Object,
            new Mock<ArchLucid.Persistence.Interfaces.IRunRepository>(MockBehavior.Strict).Object, Mock.Of<IGraphSnapshotRepository>(), storage.Object);
        await RunAsync(resumed, observer);
        Assert.Equal(shadowMode == "observe" ? 1 : 0, shadowObservations);

        RunRecord clean = NewRun(nextPolicy);
        await RunAsync(clean);
        Assert.Equal(intakeId, resumed.ContextSnapshotId);
        Assert.NotEqual(oldFindingsId, resumed.FindingsSnapshotId);
        Assert.Equal(new[] { "context_ingestion", "graph", "findings", "graph", "findings" },
            executed.Where(row => row.Run == resumed.RunId).Select(row => row.Stage));
        Assert.Equal(seals[clean.RunId], seals[resumed.RunId]);
        Assert.Equal(archived, seals[publishedPrior.RunId]);
        Assert.False(archived.SequenceEqual(seals[resumed.RunId]));

        RunRecord NewRun(byte[] policy) => new()
        {
            RunId = Guid.NewGuid(), PinnedPolicyPackIdsHashSha256 = policy, PinnedEvidencePackagePinsHashSha256 = fixedEvidence,
        };

        async Task RunAsync(RunRecord run, AuthorityTopologyRuntimeShadow? topologyShadow = null)
        {
            AuthorityRecoveryPipeline pipeline = CreatePipeline(storage.Object, transactions.Object, clock, contexts.Object,
                dependencies: new AnalysisDependencyConfiguration(new ConfigurationBuilder().Build()),
                stageOverrides: (intake.Object, graph.Object, findings.Object, artifacts.Object), topologyShadow: topologyShadow);
            using AnalysisExecutionBudget budget = new(new AnalysisStageExecutionOptions(), clock,
                topologyShadow is not null && shadowMode == "near_deadline" ? TimeSpan.FromSeconds(5) : TimeSpan.FromMinutes(5), CancellationToken.None);
            AuthorityPipelineContext ctx = new()
            {
                Run = run, Scope = scope, Request = new ContextIngestionRequest(), ExecutionBudget = budget,
                UnitOfWork = Mock.Of<IArchLucidUnitOfWork>(), UsesDurableRecovery = true,
            };
            await pipeline.ExecuteAsync(ctx, (_, _) => Task.CompletedTask, (_, _) =>
            {
                seals.Add(run.RunId, JsonSerializer.SerializeToUtf8Bytes(ctx.FindingsSnapshot!.Findings
                    .Select(finding => new { finding.FindingType, finding.Title, finding.RelatedNodeIds })));
                return Task.FromResult(run);
            }, CancellationToken.None);
        }
    }

    private sealed class ShadowEventLogger(Action onObservation) : ILogger<AuthorityTopologyRuntimeShadow>
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            var fields = Assert.IsAssignableFrom<IEnumerable<KeyValuePair<string, object?>>>(state).ToDictionary();
            Assert.Equal("Inconclusive", fields["Outcome"]);
            Assert.Equal("runtime_prerequisites_unverified", fields["Reason"]);
            onObservation();
        }
    }

    [Fact]
    public async Task Redelivery_after_handoff_commit_does_not_create_starter_tasks_twice()
    {
        ScopeContext scope = CreateScope();
        RunRecord run = new() { RunId = Guid.NewGuid(), GoldenManifestId = Guid.NewGuid(), ArtifactBundleId = Guid.NewGuid() };
        string manifest = run.GoldenManifestId.Value.ToString("D");
        Mock<IAnalysisRecoveryRepository> storage = new(MockBehavior.Strict);
        Mock<IArchLucidUnitOfWorkFactory> factory = new(MockBehavior.Strict);
        Mock<IArchLucidUnitOfWork> transaction = new();
        AnalysisRecoveryStageKey published = AuthorityRecoveryPipeline.Key(scope, run.RunId, "seal_and_publish");
        AnalysisRecoveryStageKey handoff = AuthorityRecoveryPipeline.Key(scope, run.RunId, "agent_handoff");
        bool persisted = false;
        int taskWrites = 0;
        storage.Setup(s => s.ReadAsync(published, CancellationToken.None))
            .ReturnsAsync(new AnalysisRecoveryClaim { State = "succeeded", ResultReference = manifest });
        storage.Setup(s => s.ClaimAsync(handoff, It.IsAny<string>(), It.IsAny<Guid>(), 30, 3, It.IsAny<CancellationToken>()))
            .ReturnsAsync((AnalysisRecoveryStageKey _, string version, Guid owner, int _, int _, CancellationToken _) =>
                new AnalysisRecoveryClaim
                {
                    State = persisted ? "succeeded" : "running", InputVersion = version,
                    Owner = persisted ? null : owner, Fence = 1, Attempts = 1
                });
        storage.Setup(s => s.CompleteAsync(handoff, It.IsAny<Guid>(), 1, manifest, transaction.Object,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        transaction.Setup(u => u.CommitAsync(It.IsAny<CancellationToken>())).Callback(() => persisted = true)
            .Returns(Task.CompletedTask);
        factory.Setup(f => f.CreateAsync(It.IsAny<CancellationToken>())).ReturnsAsync(transaction.Object);
        AuthorityRecoveryPipeline recovery = CreatePipeline(storage.Object, factory.Object, new FakeTimeProvider());

        await recovery.MaterializeHandoffAsync(scope, run, WriteTasks, CancellationToken.None);
        await recovery.MaterializeHandoffAsync(scope, run, WriteTasks, CancellationToken.None);

        Assert.Equal(1, taskWrites);
        factory.Verify(f => f.CreateAsync(It.IsAny<CancellationToken>()), Times.Once);

        Task WriteTasks(IArchLucidUnitOfWork? uow, CancellationToken _)
        {
            Assert.Same(transaction.Object, uow);
            taskWrites++;

            return Task.CompletedTask;
        }
    }

    private static ScopeContext CreateScope() => new()
    {
        TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid()
    };

    private static AuthorityRecoveryPipeline CreatePipeline(IAnalysisRecoveryRepository storage,
        IArchLucidUnitOfWorkFactory factory, TimeProvider clock, IContextSnapshotRepository? contexts = null,
        IGraphSnapshotRepository? graphs = null, IFindingsSnapshotRepository? findings = null,
        AnalysisDependencyConfiguration? dependencies = null,
        (IAuthorityPipelineContextIngestionStage Intake, IAuthorityPipelineGraphStage Graph,
            IAuthorityPipelineFindingsStage Findings, IAuthorityPipelineArtifactsStage Artifacts)? stageOverrides = null,
        AuthorityTopologyRuntimeShadow? topologyShadow = null)
    {
        AuthorityPipelineStageContextHydrator hydrator = new(
            contexts ?? Mock.Of<IContextSnapshotRepository>(), graphs ?? Mock.Of<IGraphSnapshotRepository>(),
            findings ?? Mock.Of<IFindingsSnapshotRepository>(), Mock.Of<IDecisionTraceRepository>(),
            Mock.Of<IGoldenManifestRepository>(), Mock.Of<IArtifactBundleRepository>());
        AuthorityPipelineStagesExecutor executor = new(
            stageOverrides?.Intake ?? Mock.Of<IAuthorityPipelineContextIngestionStage>(),
            stageOverrides?.Graph ?? Mock.Of<IAuthorityPipelineGraphStage>(),
            stageOverrides?.Findings ?? Mock.Of<IAuthorityPipelineFindingsStage>(), Mock.Of<IAuthorityPipelineDecisioningStage>(),
            stageOverrides?.Artifacts ?? Mock.Of<IAuthorityPipelineArtifactsStage>(), hydrator, Mock.Of<IRunGovernanceScopePinService>(),
            Mock.Of<IRunStageOutcomesRepository>(), NullLogger<AuthorityPipelineStagesExecutor>.Instance);
        Mock<IOptionsMonitor<AnalysisStageExecutionOptions>> options = new();
        options.SetupGet(o => o.CurrentValue).Returns(new AnalysisStageExecutionOptions
        {
            EnableDurableAuthorityRecovery = true,
            EnableDependencyAwareAnalysisReuse = dependencies is not null,
        });
        Mock<IOptionsMonitor<IntegrationEventsOptions>> integration = new();
        integration.SetupGet(o => o.CurrentValue).Returns(new IntegrationEventsOptions());

        return new AuthorityRecoveryPipeline(storage, factory, executor, options.Object, clock,
            NullLogger<AuthorityRecoveryPipeline>.Instance, integration.Object, dependencies, topologyShadow: topologyShadow);
    }
}
