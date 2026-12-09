using ArchLucid.Core.CustomerSuccess;
using ArchLucid.Persistence.CustomerSuccess;

using FluentAssertions;

namespace ArchLucid.Persistence.Tests.CustomerSuccess;

[Trait("Suite", "Core")]
[Trait("Category", "Unit")]
public sealed class InMemoryTenantCustomerSuccessRepositoryTests
{
    [SkippableFact]
    public async Task GetHealthScoreAsync_returns_null()
    {
        InMemoryTenantCustomerSuccessRepository sut = new();

        TenantHealthScoreRecord? row = await sut.GetHealthScoreAsync(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            CancellationToken.None);

        row.Should().BeNull();
    }

    [SkippableFact]
    public async Task InsertProductFeedbackAsync_does_not_surface_health_score_in_memory_stub()
    {
        InMemoryTenantCustomerSuccessRepository sut = new();
        Guid tenantId = Guid.NewGuid();
        Guid workspaceId = Guid.NewGuid();
        Guid projectId = Guid.NewGuid();

        Func<Task> act = async () => await sut.InsertProductFeedbackAsync(
            new ProductFeedbackSubmission
            {
                TenantId = tenantId,
                WorkspaceId = workspaceId,
                ProjectId = projectId,
                Score = 4
            },
            CancellationToken.None);

        await act.Should().NotThrowAsync();

        TenantHealthScoreRecord? health =
            await sut.GetHealthScoreAsync(tenantId, workspaceId, projectId, CancellationToken.None);

        health.Should().BeNull("in-memory stub does not persist health scores after feedback insert");
    }

    [SkippableFact]
    public async Task RefreshAllTenantHealthScoresAsync_completes_without_throw()
    {
        InMemoryTenantCustomerSuccessRepository sut = new();

        Func<Task> act = async () => await sut.RefreshAllTenantHealthScoresAsync(CancellationToken.None);

        await act.Should().NotThrowAsync();
    }
}
