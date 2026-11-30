using ArchLucid.Application.Planning;
using ArchLucid.Application.Planning.AdvisoryDraft;
using ArchLucid.Application.Planning.Stages;
using ArchLucid.Contracts.Requests;
using ArchLucid.Core.Llm;

using Moq;

namespace ArchLucid.Application.Tests.Planning;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class BriefPostProcessingCancellationTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Optional_judge_does_not_turn_cancellation_into_a_fallback(bool semanticUnique)
    {
        using CancellationTokenSource cancellation = new();
        Mock<IAgentCompletionClient> provider = new(MockBehavior.Strict);
        provider.Setup(p => p.CompleteJsonAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int?>(), It.IsAny<float?>(), cancellation.Token))
            .Returns(() =>
            {
                cancellation.Cancel();
                return Task.FromCanceled<string>(cancellation.Token);
            });

        Func<Task> action = semanticUnique
            ? () => new ArchitectureRequestDraftSemanticUniquePass(provider.Object).FilterDuplicatesAsync(
                ArchitectureRequestDraftListKind.Constraints, ["Request receipts"],
                ["Keep final reports"], cancellation.Token)
            : () => new BriefAssumptionEvidenceContradictionPass(provider.Object).DetectAsync(
                "Reviewers receive final reports.", ["Reports are optional"], cancellation.Token);

        OperationCanceledException error = await Assert.ThrowsAnyAsync<OperationCanceledException>(action);
        Assert.Equal(cancellation.Token, error.CancellationToken);
    }

    [Fact]
    public async Task Optional_judges_honor_a_pre_canceled_no_work_request()
    {
        using CancellationTokenSource cancellation = new();
        cancellation.Cancel();
        Mock<IAgentCompletionClient> provider = new(MockBehavior.Strict);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            new ArchitectureRequestDraftSemanticUniquePass(provider.Object).FilterDuplicatesAsync(
                ArchitectureRequestDraftListKind.Assumptions, [], [], cancellation.Token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            new BriefAssumptionEvidenceContradictionPass(provider.Object).DetectAsync(
                "The operator reviews reports.", [], cancellation.Token));

        provider.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Normalization_does_not_report_completion_after_caller_cancels()
    {
        using CancellationTokenSource cancellation = new();
        Mock<IArchitectureRequestDraftSemanticUniquePass> semantic = new();
        semantic.Setup(p => p.FilterDuplicatesAsync(
                It.IsAny<ArchitectureRequestDraftListKind>(), It.IsAny<IReadOnlyList<string>>(),
                It.IsAny<IReadOnlyList<string>>(), cancellation.Token))
            .ReturnsAsync([]);
        Mock<IBriefAssumptionEvidenceContradictionPass> contradiction = new();
        contradiction.Setup(p => p.DetectAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<string>>(), cancellation.Token))
            .Returns(() =>
            {
                cancellation.Cancel();
                return Task.FromResult<IReadOnlyList<EvidenceContradictedBriefAssumption>>([]);
            });
        Mock<IArchitectureRequestDraftProgress> progress = new();
        ArchitectureRequestDraftNormalizeStage sut = new(semantic.Object, contradiction.Object);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => sut.NormalizeAsync(
            new DraftArchitectureRequestInput { FreeTextDescription = "The operator reviews reports." },
            new ArchitectureRequestDraftExtractionResult(), progress.Object, cancellation.Token));

        progress.Verify(p => p.ReportStepAsync(It.IsAny<string>(), 3, 4), Times.Once);
        progress.Verify(p => p.ReportStepAsync(It.IsAny<string>(), 4, 4), Times.Never);
    }
}
