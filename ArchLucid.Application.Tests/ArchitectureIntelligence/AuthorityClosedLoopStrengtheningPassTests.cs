using ArchLucid.Application.ArchitectureIntelligence;
using ArchLucid.Contracts.ArchitectureIntelligence;
using ArchLucid.Contracts.Persistence.Context;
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

    [Theory]
    [InlineData("source")]
    [InlineData("reasoning")]
    [InlineData("cancellation")]
    [InlineData("storage")]
    [InlineData("blocked")]
    public async Task PrepareInlinePublicationAsync_separates_optional_review_from_enlisted_persistence(string outcome)
    {
        var orchestrator = new Mock<IClosedLoopArchitectureReasoningOrchestrator>();
        var sourceLoader = new Mock<IArchitectureIntelligenceProductRunSourceContextLoader>();
        var access = new Mock<IArchitectureKnowledgeModelAccess>();
        ScopeContext scope = new() { TenantId = Guid.NewGuid(), WorkspaceId = Guid.NewGuid(), ProjectId = Guid.NewGuid() };
        RunRecord run = new() { RunId = Guid.NewGuid(), TenantId = scope.TenantId, WorkspaceId = scope.WorkspaceId,
            ScopeProjectId = scope.ProjectId, ProjectId = "GoldenCohort_test" };
        ContextIngestionRequest request = new() { RunId = run.RunId, ProjectId = "GoldenCohort_test" };
        IArchLucidUnitOfWork unitOfWork = Mock.Of<IArchLucidUnitOfWork>();
        using CancellationTokenSource cancellation = new();
        CancellationToken ct = cancellation.Token;
        ArchitectureKnowledgeModel model = new() { ModelId = "fixture-model" };
        InvalidOperationException fault = new("Injected preparation or storage failure.");

        var load = sourceLoader.Setup(l => l.LoadForAuthorityRunAsync(scope, run, ct));
        if (outcome == "source")
            load.ThrowsAsync(fault);
        else
            load.ReturnsAsync(ArchitectureIntelligenceProductRunSourceContextLoadResult.Empty("empty"));

        orchestrator.Setup(o => o.RunForNewAuthorityRunAsync(
                It.IsAny<ClosedLoopReasoningRequest>(), scope, run, unitOfWork, ct, It.IsAny<Action<ArchitectureKnowledgeModel>>()))
            .Returns((ClosedLoopReasoningRequest _, ScopeContext _, RunRecord _, IArchLucidUnitOfWork _, CancellationToken _,
                Action<ArchitectureKnowledgeModel> capture) =>
            {
                capture(model);
                if (outcome == "reasoning")
                    return Task.FromException<ClosedLoopReasoningResult>(fault);
                if (outcome == "cancellation")
                    return Task.FromException<ClosedLoopReasoningResult>(new OperationCanceledException());
                return Task.FromResult(new ClosedLoopReasoningResult { Model = model, PublishBlocked = outcome == "blocked" });
            });
        var save = access.Setup(a => a.SaveForNewAuthorityRunAsync(scope, run, model, unitOfWork, ct));
        if (outcome == "storage")
            save.ThrowsAsync(fault);
        else
            save.Returns(Task.CompletedTask);

        AuthorityClosedLoopStrengtheningPass sut = CreateSut(orchestrator.Object, sourceLoader.Object,
            Mock.Of<IClosedLoopManifestMerger>(), Mock.Of<IArchitectureIntelligenceProductPublishService>(),
            Mock.Of<IOptionsMonitor<ArchitectureIntelligencePipelineOptions>>(), access.Object);

        if (outcome == "storage")
            Assert.Same(fault, await Assert.ThrowsAsync<InvalidOperationException>(
                () => sut.PrepareInlinePublicationAsync(scope, run, request, unitOfWork, ct)));
        else if (outcome == "cancellation")
            await Assert.ThrowsAsync<OperationCanceledException>(
                () => sut.PrepareInlinePublicationAsync(scope, run, request, unitOfWork, ct));
        else
            Assert.Null(await sut.PrepareInlinePublicationAsync(scope, run, request, unitOfWork, ct));

        access.Verify(a => a.SaveForNewAuthorityRunAsync(scope, run, model, unitOfWork, ct),
            outcome is "storage" or "blocked" ? Times.Once() : Times.Never());
    }

    private static AuthorityClosedLoopStrengtheningPass CreateSut(
        IClosedLoopArchitectureReasoningOrchestrator orchestrator,
        IArchitectureIntelligenceProductRunSourceContextLoader sourceLoader,
        IClosedLoopManifestMerger merger,
        IArchitectureIntelligenceProductPublishService publishService,
        IOptionsMonitor<ArchitectureIntelligencePipelineOptions> options,
        IArchitectureKnowledgeModelAccess? knowledgeModelAccess = null) =>
        new(
            orchestrator,
            sourceLoader,
            merger,
            publishService,
            architectureRequestRepository: null,
            options,
            NullLogger<AuthorityClosedLoopStrengtheningPass>.Instance,
            knowledgeModelAccess ?? Mock.Of<IArchitectureKnowledgeModelAccess>());
}
