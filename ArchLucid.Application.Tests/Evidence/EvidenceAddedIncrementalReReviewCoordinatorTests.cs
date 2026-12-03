using ArchLucid.Application.ArchitectureIntelligence;
using ArchLucid.Application.Evidence;
using ArchLucid.Application.Runs;
using ArchLucid.Contracts.ArchitectureIntelligence;
using ArchLucid.Contracts.Common;
using ArchLucid.Core.Audit;
using ArchLucid.Core.Configuration;
using ArchLucid.Core.Persistence.ApplicationPorts.Runs;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Data.Repositories;
using ArchLucid.Persistence.Interfaces;
using ArchLucid.Persistence.Models;
using ArchLucid.TestSupport;

using FluentAssertions;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Moq;

namespace ArchLucid.Application.Tests.Evidence;

[Trait("Category", "Unit")]
[Trait("Suite", "Application")]
public sealed class EvidenceAddedIncrementalReReviewCoordinatorTests
{
    private static readonly ScopeContext DefaultScope = new()
    {
        TenantId = ScopeIds.DefaultTenant,
        WorkspaceId = ScopeIds.DefaultWorkspace,
        ProjectId = ScopeIds.DefaultProject
    };

    [Fact]
    public async Task TryScheduleAfterBulkUploadAsync_enqueues_background_work()
    {
        Mock<IScopeContextProvider> scopeContextProvider = new();
        scopeContextProvider.Setup(provider => provider.GetCurrentScope()).Returns(DefaultScope);
        Mock<IEvidenceAddedIncrementalReReviewQueue> queue = new();
        Func<CancellationToken, Task>? captured = null;
        queue
            .Setup(q => q.EnqueueAsync(It.IsAny<Func<CancellationToken, Task>>(), It.IsAny<CancellationToken>()))
            .Callback<Func<CancellationToken, Task>, CancellationToken>((workItem, _) => captured = workItem)
            .Returns(ValueTask.CompletedTask);
        ServiceProvider services = new ServiceCollection().BuildServiceProvider();
        EvidenceAddedIncrementalReReviewCoordinator sut = new(
            scopeContextProvider.Object,
            queue.Object,
            services.GetRequiredService<IServiceScopeFactory>(),
            Options.Create(new IncrementalReReviewOnEvidenceAddedOptions { Enabled = true }),
            NullLogger<EvidenceAddedIncrementalReReviewCoordinator>.Instance);

        await sut.TryScheduleAfterBulkUploadAsync(Guid.NewGuid(), uploadedFileCount: 2, CancellationToken.None);

        queue.Verify(
            q => q.EnqueueAsync(It.IsAny<Func<CancellationToken, Task>>(), It.IsAny<CancellationToken>()),
            Times.Once);
        captured.Should().NotBeNull();
    }

    [Theory]
    [InlineData("tenant")]
    [InlineData("workspace")]
    [InlineData("project")]
    [InlineData("run")]
    [InlineData("archived")]
    public async Task Queued_review_rejects_mismatched_header_before_loading_knowledge_model(string mismatch)
    {
        Guid runId = Guid.NewGuid();
        RunRecord wrong = new()
        {
            RunId = mismatch == "run" ? Guid.NewGuid() : runId,
            TenantId = mismatch == "tenant" ? Guid.NewGuid() : DefaultScope.TenantId,
            WorkspaceId = mismatch == "workspace" ? Guid.NewGuid() : DefaultScope.WorkspaceId,
            ScopeProjectId = mismatch == "project" ? Guid.NewGuid() : DefaultScope.ProjectId,
            ArchivedUtc = mismatch == "archived" ? DateTime.UtcNow : null,
            LegacyRunStatus = nameof(ArchitectureRunStatus.ReadyForCommit),
        };
        Mock<IScopeContextProvider> scopeContextProvider = new();
        scopeContextProvider.Setup(provider => provider.GetCurrentScope()).Returns(DefaultScope);
        Mock<IEvidenceAddedIncrementalReReviewQueue> queue = new();
        Func<CancellationToken, Task>? captured = null;
        queue.Setup(q => q.EnqueueAsync(It.IsAny<Func<CancellationToken, Task>>(), It.IsAny<CancellationToken>()))
            .Callback<Func<CancellationToken, Task>, CancellationToken>((work, _) => captured = work)
            .Returns(ValueTask.CompletedTask);
        Mock<IRunRepository> runRepository = new();
        runRepository.Setup(repository => repository.GetByIdAsync(DefaultScope, runId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(wrong);
        Mock<IArchitectureKnowledgeModelAccess> modelAccess = new();
        using ServiceProvider services = new ServiceCollection()
            .AddSingleton(runRepository.Object)
            .AddSingleton(modelAccess.Object)
            .BuildServiceProvider();
        EvidenceAddedIncrementalReReviewCoordinator sut = new(
            scopeContextProvider.Object, queue.Object, services.GetRequiredService<IServiceScopeFactory>(),
            Options.Create(new IncrementalReReviewOnEvidenceAddedOptions { Enabled = true }),
            NullLogger<EvidenceAddedIncrementalReReviewCoordinator>.Instance);

        await sut.TryScheduleAfterBulkUploadAsync(runId, 1);
        captured.Should().NotBeNull();
        await captured!(CancellationToken.None);

        runRepository.Verify(repository => repository.GetByIdAsync(DefaultScope, runId, It.IsAny<CancellationToken>()), Times.Once);
        modelAccess.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task TryScheduleAfterBulkUploadAsync_background_work_records_terminal_outcome(bool cancelDuringReview)
    {
        using CancellationTokenSource cancellation = new();
        Guid runId = Guid.NewGuid();
        Mock<IScopeContextProvider> scopeContextProvider = new();
        scopeContextProvider.Setup(provider => provider.GetCurrentScope()).Returns(DefaultScope);
        Mock<IEvidenceAddedIncrementalReReviewQueue> queue = new();
        Func<CancellationToken, Task>? captured = null;
        queue
            .Setup(q => q.EnqueueAsync(It.IsAny<Func<CancellationToken, Task>>(), It.IsAny<CancellationToken>()))
            .Callback<Func<CancellationToken, Task>, CancellationToken>((workItem, _) => captured = workItem)
            .Returns(ValueTask.CompletedTask);

        RunRecord matching = new()
        {
            RunId = runId,
            TenantId = DefaultScope.TenantId,
            WorkspaceId = DefaultScope.WorkspaceId,
            ScopeProjectId = DefaultScope.ProjectId,
            LegacyRunStatus = nameof(ArchitectureRunStatus.ReadyForCommit),
        };
        Mock<IRunRepository> runRepository = new();
        runRepository
            .Setup(repository => repository.GetByIdAsync(DefaultScope, runId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(matching);
        Mock<IArchitectureKnowledgeModelAccess> modelAccess = new();
        ArchitectureKnowledgeModel model = new()
        {
            Elements =
            [
                new ArchitectureModelElement
                {
                    ElementId = "element-1",
                    Name = "Element 1"
                }
            ]
        };
        modelAccess
            .Setup(access => access.GetForLoadedRunAsync(DefaultScope, matching, It.IsAny<CancellationToken>()))
            .ReturnsAsync(model);
        Mock<IIncrementalReReviewService> reReviewService = new();
        reReviewService
            .Setup(service => service.ReReviewAsync(
                model,
                It.IsAny<ReReviewScope>(),
                It.IsAny<IAsyncSpecialistReviewService>(),
                It.IsAny<CancellationToken>()))
            .Returns((ArchitectureKnowledgeModel _, ReReviewScope _, IAsyncSpecialistReviewService _, CancellationToken token) =>
            {
                if (cancelDuringReview)
                {
                    cancellation.Cancel();
                    return Task.FromCanceled<IncrementalReReviewResult>(token);
                }

                return Task.FromResult(new IncrementalReReviewResult
                {
                    SpecialistResults = [new SpecialistReviewResult()]
                });
            });
        Mock<IRunStageOutcomesRepository> runStageOutcomesRepository = new();
        Mock<IAuditService> auditService = new();
        Mock<IAsyncSpecialistReviewService> specialistReviewService = new();
        Mock<IReRunExecuteSealedManifestPinGate> sealedManifestPinGate = new();
        sealedManifestPinGate
            .Setup(gate => gate.EnsureReadyAsync(runId.ToString("N"), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        ServiceProvider services = new ServiceCollection()
            .AddSingleton(runRepository.Object)
            .AddSingleton(modelAccess.Object)
            .AddSingleton(sealedManifestPinGate.Object)
            .AddSingleton(reReviewService.Object)
            .AddSingleton(runStageOutcomesRepository.Object)
            .AddSingleton(auditService.Object)
            .AddSingleton(specialistReviewService.Object)
            .BuildServiceProvider();
        EvidenceAddedIncrementalReReviewCoordinator sut = new(
            scopeContextProvider.Object,
            queue.Object,
            services.GetRequiredService<IServiceScopeFactory>(),
            Options.Create(new IncrementalReReviewOnEvidenceAddedOptions { Enabled = true }),
            NullLogger<EvidenceAddedIncrementalReReviewCoordinator>.Instance);

        await sut.TryScheduleAfterBulkUploadAsync(runId, uploadedFileCount: 2, CancellationToken.None);
        captured.Should().NotBeNull();

        Func<Task> runWork = () => captured!(cancellation.Token);
        if (cancelDuringReview)
        {
            await runWork.Should().ThrowAsync<OperationCanceledException>();
        }
        else
        {
            await runWork();
        }

        runStageOutcomesRepository.Verify(
            repository => repository.RecordStageCompletedAsync(
                runId,
                "incremental-re-review-evidence-added",
                cancelDuringReview ? "error" : "succeeded",
                It.IsAny<DateTime>(),
                It.Is<CancellationToken>(token => !token.IsCancellationRequested)),
            Times.Once);
        sealedManifestPinGate.Verify(
            gate => gate.EnsureReadyAsync(runId.ToString("N"), It.IsAny<CancellationToken>()),
            Times.Once);
        runStageOutcomesRepository.Verify(
            repository => repository.RecordStageStartedAsync(runId, "incremental-re-review-evidence-added", It.IsAny<DateTime>(), It.IsAny<CancellationToken>()),
            Times.Once);
        reReviewService.Verify(
            service => service.ReReviewAsync(
                model,
                It.Is<ReReviewScope>(scope =>
                    scope.Trigger == ReReviewTrigger.EvidenceAdded
                    && !scope.FullReReview
                    && scope.IncludeGlobalInvariantChecks
                    && scope.AffectedElementIds.SequenceEqual(new[] { "element-1" })),
                specialistReviewService.Object,
                It.IsAny<CancellationToken>()),
            Times.Once);
        auditService.Verify(
            service => service.LogAsync(
                It.Is<AuditEvent>(auditEvent =>
                    auditEvent.EventType == AuditEventTypes.Run.IncrementalReReviewCompleted
                    && auditEvent.RunId == runId
                    && auditEvent.TenantId == DefaultScope.TenantId
                    && auditEvent.WorkspaceId == DefaultScope.WorkspaceId
                    && auditEvent.ProjectId == DefaultScope.ProjectId),
                It.IsAny<CancellationToken>()),
            cancelDuringReview ? Times.Never() : Times.Once());
    }
}
