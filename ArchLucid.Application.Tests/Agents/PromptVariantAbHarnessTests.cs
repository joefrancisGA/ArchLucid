using ArchLucid.Application.Agents;
using ArchLucid.Contracts.Agents;

using FluentAssertions;

using Moq;

namespace ArchLucid.Application.Tests.Agents;

[Trait("Category", "Unit")]
public sealed class PromptVariantAbHarnessTests
{
    [Fact]
    public async Task RecommendAsync_never_suggests_auto_promote_without_samples()
    {
        Mock<IPromptVariantStatsService> stats = new(MockBehavior.Strict);
        stats.Setup(s => s.GetStatsAsync("topology-agent", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PromptVariantStatsResponse
            {
                PromptTemplateName = "topology-agent",
                Variants =
                [
                    new PromptVariantStatsItem { VariantKey = "a", SampleCount = 1, MeanSemanticScore = 0.95 },
                ],
            });

        PromptVariantAbHarness sut = new(stats.Object);

        IReadOnlyList<PromptVariantAbHarnessRecommendation> rows =
            await sut.RecommendAsync("topology-agent", CancellationToken.None);

        rows.Should().ContainSingle();
        rows[0].Recommendation.Should().Contain("owner");
    }
}