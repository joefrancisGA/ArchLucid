using ArchLucid.Application.ArchitectureIntelligence;
using ArchLucid.Contracts.ArchitectureIntelligence;
using ArchLucid.Contracts.Persistence.Context;
using ArchLucid.Contracts.Findings;
using ArchLucid.Core.Manifest;
using ArchLucid.Core.Scoping;
using ArchLucid.Core.Transactions;
using ArchLucid.Persistence.Models;

using FluentAssertions;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Moq;

namespace ArchLucid.Application.Tests.ArchitectureIntelligence;

[Trait("Category", "Unit")]
public sealed class AuthorityClosedLoopStrengtheningPassTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Inline_preparation_failure_leaves_the_owner_transaction_untouched(bool failDuringReasoning)
    {
        InlinePreparationHarness fixture = new();
        IOException failure = new("Optional review input unavailable.");
        if (failDuringReasoning)
            fixture.Orchestrator.Setup(o => o.PrepareForNewAuthorityRunAsync(It.IsAny<ClosedLoopReasoningRequest>(),
                fixture.Scope, fixture.Run, fixture.Unit, CancellationToken.None)).ThrowsAsync(failure);
        else
            fixture.Loader.Setup(l => l.LoadForAuthorityRunAsync(fixture.Scope, fixture.Run, CancellationToken.None)).ThrowsAsync(failure);

        (await fixture.PrepareAsync()).Should().BeNull();
        fixture.Loader.Verify(l => l.LoadForAuthorityRunAsync(fixture.Scope, fixture.Run, CancellationToken.None), Times.Once);
        fixture.Orchestrator.Verify(o => o.PrepareForNewAuthorityRunAsync(It.IsAny<ClosedLoopReasoningRequest>(), fixture.Scope,
            fixture.Run, fixture.Unit, CancellationToken.None), failDuringReasoning ? Times.Once() : Times.Never());
        fixture.ModelAccess.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Inline_preparation_propagates_cancellation()
    {
        InlinePreparationHarness fixture = new();
        fixture.Orchestrator.Setup(o => o.PrepareForNewAuthorityRunAsync(It.IsAny<ClosedLoopReasoningRequest>(),
            fixture.Scope, fixture.Run, fixture.Unit, CancellationToken.None)).ThrowsAsync(new OperationCanceledException());

        await Assert.ThrowsAsync<OperationCanceledException>(fixture.PrepareAsync);
        fixture.ModelAccess.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Inline_model_write_failure_propagates_for_pipeline_rollback()
    {
        InlinePreparationHarness fixture = new();
        ArchitectureKnowledgeModel model = new();
        fixture.Orchestrator.Setup(o => o.PrepareForNewAuthorityRunAsync(It.IsAny<ClosedLoopReasoningRequest>(),
            fixture.Scope, fixture.Run, fixture.Unit, CancellationToken.None))
            .ReturnsAsync(new AuthorityClosedLoopPreparation(new ClosedLoopReasoningResult { PublishBlocked = true }, model));
        IOException failure = new("The enlisted model write failed.");
        fixture.ModelAccess.Setup(m => m.SaveForNewAuthorityRunAsync(fixture.Scope, fixture.Run, model, fixture.Unit,
            CancellationToken.None)).ThrowsAsync(failure);

        (await Assert.ThrowsAsync<IOException>(fixture.PrepareAsync)).Should().BeSameAs(failure);
        fixture.ModelAccess.Verify(m => m.SaveForNewAuthorityRunAsync(fixture.Scope, fixture.Run, model, fixture.Unit,
            CancellationToken.None), Times.Once);
    }

    private sealed class InlinePreparationHarness
    {
        internal Mock<IClosedLoopArchitectureReasoningOrchestrator> Orchestrator { get; } = new(MockBehavior.Strict);
        internal Mock<IArchitectureIntelligenceProductRunSourceContextLoader> Loader { get; } = new(MockBehavior.Strict);
        internal Mock<IArchitectureKnowledgeModelAccess> ModelAccess { get; } = new(MockBehavior.Strict);
        internal ScopeContext Scope { get; } = new() { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        internal RunRecord Run { get; }
        internal IArchLucidUnitOfWork Unit { get; } = Mock.Of<IArchLucidUnitOfWork>(MockBehavior.Strict);

        internal InlinePreparationHarness()
        {
            Run = new RunRecord { RunId = Guid.NewGuid(), TenantId = Scope.TenantId, WorkspaceId = Scope.WorkspaceId, ScopeProjectId = Scope.ProjectId };
            Loader.Setup(l => l.LoadForAuthorityRunAsync(Scope, Run, CancellationToken.None))
                .ReturnsAsync(ArchitectureIntelligenceProductRunSourceContextLoadResult.Empty("empty"));
        }

        internal Task<AuthorityClosedLoopPublication?> PrepareAsync()
        {
            var sut = CreateSut(Orchestrator.Object, Loader.Object, Mock.Of<IClosedLoopManifestMerger>(),
                Mock.Of<IArchitectureIntelligenceProductPublishService>(), Mock.Of<IOptionsMonitor<ArchitectureIntelligencePipelineOptions>>(), ModelAccess.Object);
            return sut.PrepareInlinePublicationAsync(Scope, Run, new ContextIngestionRequest { RunId = Run.RunId, ProjectId = "GoldenCohort_test" },
                Unit, CancellationToken.None);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Manifest_cannot_use_product_findings_that_were_not_revalidated(bool cacheHit)
    {
        var orchestrator = new Mock<IClosedLoopArchitectureReasoningOrchestrator>();
        var loader = new Mock<IArchitectureIntelligenceProductRunSourceContextLoader>();
        var publisher = new Mock<IArchitectureIntelligenceProductPublishService>();
        var merger = new Mock<IClosedLoopManifestMerger>();
        var options = new Mock<IOptionsMonitor<ArchitectureIntelligencePipelineOptions>>();
        options.SetupGet(x => x.CurrentValue).Returns(new ArchitectureIntelligencePipelineOptions { StrengthenAllReviewPackages = true });
        var result = new ClosedLoopReasoningResult { CacheHit = cacheHit, ProductFindings = [new Finding { FindingId = "candidate" }] };
        orchestrator.Setup(x => x.RunAsync(It.IsAny<ClosedLoopReasoningRequest>(), CancellationToken.None)).ReturnsAsync(result);
        loader.Setup(x => x.LoadAsync(It.IsAny<string>(), CancellationToken.None))
            .ReturnsAsync(ArchitectureIntelligenceProductRunSourceContextLoadResult.Empty("empty"));
        publisher.Setup(x => x.PublishAsync(result, It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
                It.IsAny<string>(), CancellationToken.None))
            .Callback(() => result.ProductFindings = [])
            .ReturnsAsync(new ArchitectureIntelligencePublishResult());
        merger.Setup(x => x.MergeStrengtheningResult(It.IsAny<ManifestDocument>(), result, null))
            .Callback(() => result.ProductFindings.Should().BeEmpty())
            .Returns(new ClosedLoopManifestMergeResult());

        var sut = CreateSut(orchestrator.Object, loader.Object, merger.Object, publisher.Object, options.Object);
        await sut.TryStrengthenManifestAsync(
            new ScopeContext { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() },
            new RunRecord { RunId = Guid.NewGuid(), ProjectId = "project" },
            new ContextIngestionRequest { RunId = Guid.NewGuid(), ProjectId = "project" },
            new ManifestDocument(), CancellationToken.None);

        publisher.Verify(x => x.PublishAsync(result, It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(),
            It.IsAny<string>(), CancellationToken.None), cacheHit ? Times.Never() : Times.Once());
        merger.Verify(x => x.MergeStrengtheningResult(It.IsAny<ManifestDocument>(), result, null),
            cacheHit ? Times.Never() : Times.Once());
    }

    [Fact]
    public async Task TryStrengthenManifestAsync_is_noop_when_flag_disabled()
    {
        Mock<IClosedLoopArchitectureReasoningOrchestrator> orchestrator = new();
        Mock<IArchitectureIntelligenceProductRunSourceContextLoader> sourceLoader = new();
        Mock<IClosedLoopManifestMerger> merger = new();
        Mock<IArchitectureIntelligenceProductPublishService> publishService = new();

        Mock<IOptionsMonitor<ArchitectureIntelligencePipelineOptions>> options = new();
        options.SetupGet(static m => m.CurrentValue)
            .Returns(new ArchitectureIntelligencePipelineOptions { StrengthenDefaultPackage = false });

        AuthorityClosedLoopStrengtheningPass sut = CreateSut(
            orchestrator.Object,
            sourceLoader.Object,
            merger.Object,
            publishService.Object,
            options.Object);

        await sut.TryStrengthenManifestAsync(
            new ScopeContext { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() },
            new RunRecord { RunId = Guid.NewGuid(), ProjectId = "GoldenCohort_test" },
            new ContextIngestionRequest { RunId = Guid.NewGuid(), ProjectId = "GoldenCohort_test" },
            new ManifestDocument(),
            CancellationToken.None);

        orchestrator.Verify(
            static o => o.RunAsync(It.IsAny<ClosedLoopReasoningRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
        merger.Verify(
            static m => m.MergeStrengtheningResult(
                It.IsAny<ManifestDocument>(),
                It.IsAny<ClosedLoopReasoningResult>(),
                It.IsAny<Contracts.Requests.ArchitectureRequest>()),
            Times.Never);
    }

    [Fact]
    public async Task TryStrengthenManifestAsync_runs_for_non_golden_cohort_when_strengthen_all_enabled()
    {
        Mock<IClosedLoopArchitectureReasoningOrchestrator> orchestrator = new();
        orchestrator
            .Setup(static o => o.RunAsync(It.IsAny<ClosedLoopReasoningRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ClosedLoopReasoningResult());

        Mock<IArchitectureIntelligenceProductRunSourceContextLoader> sourceLoader = new();
        sourceLoader
            .Setup(static l => l.LoadAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ArchitectureIntelligenceProductRunSourceContextLoadResult.Empty("empty"));

        Mock<IClosedLoopManifestMerger> merger = new();
        merger
            .Setup(static m => m.MergeStrengtheningResult(
                It.IsAny<ManifestDocument>(),
                It.IsAny<ClosedLoopReasoningResult>(),
                It.IsAny<Contracts.Requests.ArchitectureRequest>()))
            .Returns(new ClosedLoopManifestMergeResult());

        Mock<IArchitectureIntelligenceProductPublishService> publishService = new();

        Mock<IOptionsMonitor<ArchitectureIntelligencePipelineOptions>> options = new();
        options.SetupGet(static m => m.CurrentValue)
            .Returns(new ArchitectureIntelligencePipelineOptions
            {
                StrengthenDefaultPackage = true,
                StrengthenAllReviewPackages = true,
            });

        AuthorityClosedLoopStrengtheningPass sut = CreateSut(
            orchestrator.Object,
            sourceLoader.Object,
            merger.Object,
            publishService.Object,
            options.Object);

        await sut.TryStrengthenManifestAsync(
            new ScopeContext { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() },
            new RunRecord { RunId = Guid.NewGuid(), ProjectId = "CustomerPayments" },
            new ContextIngestionRequest { RunId = Guid.NewGuid(), ProjectId = "CustomerPayments" },
            new ManifestDocument(),
            CancellationToken.None);

        orchestrator.Verify(
            static o => o.RunAsync(
                It.Is<ClosedLoopReasoningRequest>(request => request.PublishToProduct),
                It.IsAny<CancellationToken>()),
            Times.Once);
        merger.Verify(
            static m => m.MergeStrengtheningResult(
                It.IsAny<ManifestDocument>(),
                It.IsAny<ClosedLoopReasoningResult>(),
                It.IsAny<Contracts.Requests.ArchitectureRequest>()),
            Times.Once);
    }

    [Fact]
    public async Task TryStrengthenManifestAsync_skips_non_golden_cohort_when_only_default_package_flag_enabled()
    {
        Mock<IClosedLoopArchitectureReasoningOrchestrator> orchestrator = new();
        Mock<IArchitectureIntelligenceProductRunSourceContextLoader> sourceLoader = new();
        Mock<IClosedLoopManifestMerger> merger = new();
        Mock<IArchitectureIntelligenceProductPublishService> publishService = new();

        Mock<IOptionsMonitor<ArchitectureIntelligencePipelineOptions>> options = new();
        options.SetupGet(static m => m.CurrentValue)
            .Returns(new ArchitectureIntelligencePipelineOptions { StrengthenDefaultPackage = true });

        AuthorityClosedLoopStrengtheningPass sut = CreateSut(
            orchestrator.Object,
            sourceLoader.Object,
            merger.Object,
            publishService.Object,
            options.Object);

        await sut.TryStrengthenManifestAsync(
            new ScopeContext { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() },
            new RunRecord { RunId = Guid.NewGuid(), ProjectId = "CustomerPayments" },
            new ContextIngestionRequest { RunId = Guid.NewGuid(), ProjectId = "CustomerPayments" },
            new ManifestDocument(),
            CancellationToken.None);

        orchestrator.Verify(
            static o => o.RunAsync(It.IsAny<ClosedLoopReasoningRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    private static AuthorityClosedLoopStrengtheningPass CreateSut(
        IClosedLoopArchitectureReasoningOrchestrator orchestrator,
        IArchitectureIntelligenceProductRunSourceContextLoader sourceLoader,
        IClosedLoopManifestMerger merger,
        IArchitectureIntelligenceProductPublishService publishService,
        IOptionsMonitor<ArchitectureIntelligencePipelineOptions> options,
        IArchitectureKnowledgeModelAccess? modelAccess = null) =>
        new(
            orchestrator,
            sourceLoader,
            merger,
            publishService,
            architectureRequestRepository: null,
            options,
            NullLogger<AuthorityClosedLoopStrengtheningPass>.Instance,
            modelAccess ?? Mock.Of<IArchitectureKnowledgeModelAccess>());
}
