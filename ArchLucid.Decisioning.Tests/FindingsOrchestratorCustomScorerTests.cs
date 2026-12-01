using ArchLucid.Contracts.Architecture;
using ArchLucid.Contracts.Findings;
using ArchLucid.Contracts.Persistence.Graph;
using ArchLucid.Core.Findings;
using ArchLucid.Decisioning.Configuration;
using ArchLucid.Decisioning.Interfaces;
using ArchLucid.Decisioning.Services;

using FluentAssertions;

using Microsoft.Extensions.Options;

using Moq;

namespace ArchLucid.Decisioning.Tests;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class FindingsOrchestratorCustomScorerTests
{
    [Fact]
    public async Task Compose_uses_supplied_scorer_on_the_actual_findings()
    {
        Finding observation = new()
        {
            FindingId = "sample-observation",
            FindingType = "SampleObservation",
            EngineType = "sample-engine",
            Category = "Operations",
            Title = "Batch processing observation",
        };
        Mock<IFindingEngine> engine = new();
        engine.SetupGet(item => item.EngineType).Returns(observation.EngineType);
        engine.SetupGet(item => item.Category).Returns(observation.Category);
        engine.Setup(item => item.AnalyzeAsync(
                It.IsAny<GraphSnapshot>(), It.IsAny<FindingAnalysisContext?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([observation]);
        Mock<IInsightDensityGate> gate = new(MockBehavior.Strict);
        gate.Setup(item => item.Score(
                It.IsAny<InsightDensityGateCandidate>(), It.IsAny<IReadOnlyList<InsightDensityGateCandidate>>()))
            .Returns(new InsightDensityGateResult
            {
                InsightDensityScore = 17,
                Treatment = FindingTreatment.DemoteToChecklist,
                Classification = FindingClassification.ChecklistCoverage,
            });

        FindingsOrchestrator sut = FindingsOrchestratorComposer.Compose(
            [engine.Object],
            Mock.Of<IFindingPayloadValidator>(),
            Options.Create(new HumanReviewFindingOptions()),
            gate.Object);

        FindingsSnapshot snapshot = await sut.GenerateFindingsSnapshotAsync(
            Guid.NewGuid(), Guid.NewGuid(), new GraphSnapshot { GraphSnapshotId = Guid.NewGuid() }, CancellationToken.None);

        gate.Verify(item => item.Score(
            It.IsAny<InsightDensityGateCandidate>(), It.IsAny<IReadOnlyList<InsightDensityGateCandidate>>()), Times.Once);
        snapshot.ChecklistCoverage.Should().ContainSingle(item => item.FindingId == observation.FindingId
            && item.InsightDensityScore == 17);
    }
}
