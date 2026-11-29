using ArchLucid.Application.ArchitectureIntelligence;
using ArchLucid.Contracts.ArchitectureIntelligence;
using ArchLucid.Core.Scoping;
using ArchLucid.Persistence.Models;

using Moq;

namespace ArchLucid.Application.Tests.ArchitectureIntelligence;

[Trait("Category", "Unit")]
public sealed class ArchitectureIntelligenceAuthorityFindingsContributorTests
{
    [Fact]
    public async Task ContributeAsync_uses_the_pipeline_header_without_reloading_the_run()
    {
        ScopeContext scope = new()
        {
            TenantId = Guid.NewGuid(),
            WorkspaceId = Guid.NewGuid(),
            ProjectId = Guid.NewGuid(),
        };
        RunRecord run = new()
        {
            RunId = Guid.NewGuid(),
            TenantId = scope.TenantId,
            WorkspaceId = scope.WorkspaceId,
            ScopeProjectId = scope.ProjectId,
        };
        ArchitectureKnowledgeModel model = new();
        CancellationToken ct = CancellationToken.None;
        Mock<IArchitectureKnowledgeModelAccess> models = new(MockBehavior.Strict);
        models.Setup(m => m.GetForLoadedRunAsync(scope, run, ct)).ReturnsAsync(model);
        Mock<IAsyncSpecialistReviewService> specialists = new(MockBehavior.Strict);
        specialists.Setup(s => s.ReviewAsync(model, null, ct)).ReturnsAsync(new SpecialistReviewResult());
        ArchitectureIntelligenceAuthorityFindingsContributor contributor = new(
            models.Object, specialists.Object, Mock.Of<ISpecialistFindingsSubstantiationService>());

        var findings = await contributor.ContributeAsync(scope, run, ct);

        Assert.Empty(findings);
        models.Verify(m => m.GetForLoadedRunAsync(scope, run, ct), Times.Once);
        models.VerifyNoOtherCalls();
        specialists.Verify(s => s.ReviewAsync(model, null, ct), Times.Once);
    }
}
