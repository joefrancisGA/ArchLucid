using ArchLucid.Contracts.Advisory.Learning;
using ArchLucid.Contracts.Advisory.Workflow;
using ArchLucid.Persistence.Advisory;

namespace ArchLucid.Persistence.Tests.Advisory;

[Trait("Category", "Unit")]
public sealed class RecommendationScopeHistoryTests
{
    private static readonly Guid Tenant = Guid.NewGuid();
    private static readonly Guid Workspace = Guid.NewGuid();
    private static readonly Guid Project = Guid.NewGuid();
    private static readonly Guid Run = Guid.NewGuid();
    private static readonly DateTime Start = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Feedback_counts_reviewed_rows_from_beyond_the_first_500()
    {
        InMemoryRecommendationRepository repo = await SeedAsync(1001);
        RecommendationFeedbackAnalyzer analyzer = new(repo);

        IReadOnlyDictionary<string, int> counts = await analyzer.GetStatusCountsByCategoryAsync(
            Tenant, Workspace, Project, CancellationToken.None);

        Assert.Equal(500, counts["Cost:Accepted"]);
        Assert.Equal(500, counts["Cost:Proposed"]);
    }

    [Fact]
    public async Task Learning_reads_up_to_the_documented_history_limit()
    {
        int cap = RecommendationLearningAlgorithmVersions.RebuildBatchCap;
        InMemoryRecommendationRepository repo = await SeedAsync(cap);

        var results = await repo.ListByScopeAsync(Tenant, Workspace, Project, null, cap, CancellationToken.None);

        Assert.Equal(cap, results.Count);
        Assert.Equal(Start.AddSeconds(cap - 1), results[0].LastUpdatedUtc);
        Assert.Equal(Start, results[^1].LastUpdatedUtc);
    }

    [Fact]
    public async Task Default_and_per_run_limits_are_unchanged()
    {
        InMemoryRecommendationRepository repo = await SeedAsync(501);
        var defaultRows = await repo.ListByScopeAsync(Tenant, Workspace, Project, null, 0, CancellationToken.None);
        var runRows = await repo.ListByRunAsync(Tenant, Workspace, Project, Run, CancellationToken.None);

        Assert.Equal(50, defaultRows.Count);
        Assert.Equal(500, runRows.Count);
    }

    [Fact]
    public async Task Scoped_history_still_filters_by_status_and_project()
    {
        InMemoryRecommendationRepository repo = await SeedAsync(501);
        var results = await repo.ListByScopeAsync(
            Tenant, Workspace, Project, RecommendationStatus.Accepted, 1000, CancellationToken.None);
        var otherProject = await repo.ListByScopeAsync(
            Tenant, Workspace, Guid.NewGuid(), RecommendationStatus.Accepted, 1000, CancellationToken.None);

        Assert.Single(results);
        Assert.Empty(otherProject);
    }

    private static async Task<InMemoryRecommendationRepository> SeedAsync(int count)
    {
        InMemoryRecommendationRepository repo = new();
        for (int i = 0; i < count; i++)
        {
            await repo.UpsertAsync(new RecommendationRecord
            {
                RecommendationId = Guid.NewGuid(),
                TenantId = Tenant,
                WorkspaceId = Workspace,
                ProjectId = Project,
                RunId = Run,
                Title = "Recommendation",
                Category = "Cost",
                Status = i < count - 500 ? RecommendationStatus.Accepted : RecommendationStatus.Proposed,
                CreatedUtc = Start.AddSeconds(i),
                LastUpdatedUtc = Start.AddSeconds(i)
            }, CancellationToken.None);
        }
        return repo;
    }
}
