using ArchLucid.Contracts.Advisory.Workflow;
using ArchLucid.Core.Persistence.Ports;
using ArchLucid.Core.Scoping;

using Moq;

namespace ArchLucid.Persistence.Tests.Advisory;

[Trait("Category", "Unit")]
[Trait("Suite", "Core")]
public sealed class RecommendationWorkflowServiceNoOpTests
{
    [Fact]
    public async Task ApplyActionAsync_does_not_write_for_an_unsupported_action()
    {
        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
        };
        Guid recommendationId = Guid.NewGuid();
        DateTime reviewedUtc = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        RecommendationRecord recommendation = new()
        {
            RecommendationId = recommendationId,
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ProjectId = scope.ProjectId,
            Status = RecommendationStatus.Accepted,
            ReviewedByUserId = "original",
            ReviewedByUserName = "Original reviewer",
            ReviewComment = "Original comment",
            ResolutionRationale = "Original rationale",
            LastUpdatedUtc = reviewedUtc,
        };

        CancellationToken ct = CancellationToken.None;
        Mock<IRecommendationRepository> repository = new();
        repository.Setup(r => r.GetByIdAsync(scope, recommendationId, ct)).ReturnsAsync(recommendation);
        RecommendationWorkflowService service = new(repository.Object);

        RecommendationRecord? result = await service.ApplyActionAsync(
            scope,
            recommendationId,
            "another",
            "Another reviewer",
            new RecommendationActionRequest { Action = "Unknown", Comment = "New comment", Rationale = "New rationale" },
            ct);

        result.Should().BeSameAs(recommendation);
        recommendation.Status.Should().Be(RecommendationStatus.Accepted);
        recommendation.ReviewedByUserId.Should().Be("original");
        recommendation.ReviewedByUserName.Should().Be("Original reviewer");
        recommendation.ReviewComment.Should().Be("Original comment");
        recommendation.ResolutionRationale.Should().Be("Original rationale");
        recommendation.LastUpdatedUtc.Should().Be(reviewedUtc);
        repository.Verify(r => r.UpsertAsync(It.IsAny<RecommendationRecord>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
